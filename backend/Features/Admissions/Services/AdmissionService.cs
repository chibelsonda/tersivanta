using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Notifications.Services;
using Tersivanta.Api.Features.Admissions.Entities;
using Tersivanta.Api.Features.Admissions.Requests;
using Tersivanta.Api.Features.Admissions.Responses;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Admissions.Services;

public sealed class AdmissionService(AppDbContext db, NotificationService notifications)
{
    public async Task<PagedResponse<AdmissionListItemResponse>> ListAsync(ClaimsPrincipal user, int page, int pageSize, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.AdmissionApplications
            .AsNoTracking()
            .Where(application => application.Program!.InstitutionId == institutionId);
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(application => application.SubmittedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(application => new AdmissionListItemResponse(
                application.PublicId,
                application.Applicant!.FirstName + " " + application.Applicant.LastName,
                application.ApplicationNumber,
                application.Program!.Code + " · " + application.Program.Name,
                application.Type,
                application.SubmittedAtUtc,
                application.Status))
            .ToListAsync(cancellationToken);

        return new(items, total);
    }

    public async Task<AdmissionDetailResponse?> GetAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        return await db.AdmissionApplications
            .AsNoTracking()
            .Where(application => application.PublicId == publicId && application.Program!.InstitutionId == institutionId)
            .Select(application => new AdmissionDetailResponse(
                application.PublicId,
                application.ApplicationNumber,
                application.Applicant!.FirstName + " " + application.Applicant.LastName,
                application.Applicant.Email,
                application.Applicant.Phone,
                application.Program!.Code + " · " + application.Program.Name,
                application.Campus!.Name,
                application.Type,
                application.SubmittedAtUtc,
                application.Status,
                application.ConvertedStudentId.HasValue,
                application.Requirements
                    .OrderBy(requirement => requirement.AdmissionRequirement!.Code)
                    .Select(requirement => new AdmissionRequirementResponse(
                        requirement.AdmissionRequirement!.PublicId,
                        requirement.AdmissionRequirement.Code,
                        requirement.AdmissionRequirement.Name,
                        requirement.AdmissionRequirement.IsRequired,
                        requirement.Status,
                        requirement.VerifiedAtUtc))
                    .ToList(),
                application.Documents
                    .OrderByDescending(document => document.SubmittedAtUtc)
                    .Select(document => new AdmissionDocumentResponse(document.PublicId, document.DocumentType, document.FileName, document.Status, document.Notes, document.SubmittedAtUtc, document.VerifiedAtUtc, document.Content != null))
                    .ToList(),
                application.Exams
                    .OrderByDescending(exam => exam.ScheduledAtUtc)
                    .Select(exam => new AdmissionExamResponse(exam.PublicId, exam.ExamType, exam.ScheduledAtUtc, exam.Status, exam.Score, exam.Notes, exam.CompletedAtUtc))
                    .ToList(),
                application.Interviews
                    .OrderByDescending(interview => interview.ScheduledAtUtc)
                    .Select(interview => new AdmissionInterviewResponse(interview.PublicId, interview.Interviewer, interview.ScheduledAtUtc, interview.Status, interview.Rating, interview.Notes, interview.CompletedAtUtc))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<AdmissionDetailResponse> CreateDocumentAsync(ClaimsPrincipal user, Guid publicId, CreateAdmissionDocumentRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var application = await FindApplicationAsync(publicId, institutionId, cancellationToken);
        var document = await db.AdmissionDocuments.SingleOrDefaultAsync(item => item.AdmissionApplicationId == application.Id && item.DocumentType == request.DocumentType.Trim() && item.FileName == request.FileName.Trim(), cancellationToken);
        if (document is null)
        {
            db.AdmissionDocuments.Add(new AdmissionDocument
            {
                AdmissionApplicationId = application.Id,
                DocumentType = request.DocumentType.Trim(),
                FileName = request.FileName.Trim(),
                Notes = request.Notes?.Trim() ?? "",
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        return (await GetAsync(user, publicId, cancellationToken))!;
    }

    public async Task<AdmissionDetailResponse> UpdateDocumentAsync(ClaimsPrincipal user, Guid publicId, Guid documentPublicId, UpdateAdmissionDocumentRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        _ = await FindApplicationAsync(publicId, institutionId, cancellationToken);
        var document = await db.AdmissionDocuments.SingleOrDefaultAsync(item => item.PublicId == documentPublicId && item.AdmissionApplication!.PublicId == publicId && item.AdmissionApplication.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The admission document was not found.");
        document.Status = NormalizeDocumentStatus(request.Status);
        document.Notes = request.Notes?.Trim() ?? document.Notes;
        document.VerifiedAtUtc = document.Status == "Verified" ? document.VerifiedAtUtc ?? DateTime.UtcNow : null;
        await db.SaveChangesAsync(cancellationToken);
        return (await GetAsync(user, publicId, cancellationToken))!;
    }

    public async Task<AdmissionDetailResponse> ScheduleExamAsync(ClaimsPrincipal user, Guid publicId, CreateAdmissionExamRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var application = await FindApplicationAsync(publicId, institutionId, cancellationToken);
        db.AdmissionExams.Add(new AdmissionExam { AdmissionApplicationId = application.Id, ExamType = request.ExamType.Trim(), ScheduledAtUtc = request.ScheduledAtUtc });
        await db.SaveChangesAsync(cancellationToken);
        return (await GetAsync(user, publicId, cancellationToken))!;
    }

    public async Task<AdmissionDetailResponse> RecordExamResultAsync(ClaimsPrincipal user, Guid publicId, Guid examPublicId, RecordAdmissionExamResultRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        _ = await FindApplicationAsync(publicId, institutionId, cancellationToken);
        var exam = await db.AdmissionExams.SingleOrDefaultAsync(item => item.PublicId == examPublicId && item.AdmissionApplication!.PublicId == publicId && item.AdmissionApplication.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The admission exam was not found.");
        exam.Status = NormalizeExamStatus(request.Status);
        exam.Score = request.Score;
        exam.Notes = request.Notes?.Trim() ?? exam.Notes;
        exam.CompletedAtUtc = exam.Status is "Completed" or "Failed" or "No show" ? exam.CompletedAtUtc ?? DateTime.UtcNow : null;
        await db.SaveChangesAsync(cancellationToken);
        return (await GetAsync(user, publicId, cancellationToken))!;
    }

    public async Task<AdmissionDetailResponse> ScheduleInterviewAsync(ClaimsPrincipal user, Guid publicId, CreateAdmissionInterviewRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var application = await FindApplicationAsync(publicId, institutionId, cancellationToken);
        db.AdmissionInterviews.Add(new AdmissionInterview { AdmissionApplicationId = application.Id, Interviewer = request.Interviewer.Trim(), ScheduledAtUtc = request.ScheduledAtUtc });
        await db.SaveChangesAsync(cancellationToken);
        return (await GetAsync(user, publicId, cancellationToken))!;
    }

    public async Task<AdmissionDetailResponse> RecordInterviewResultAsync(ClaimsPrincipal user, Guid publicId, Guid interviewPublicId, RecordAdmissionInterviewResultRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        _ = await FindApplicationAsync(publicId, institutionId, cancellationToken);
        var interview = await db.AdmissionInterviews.SingleOrDefaultAsync(item => item.PublicId == interviewPublicId && item.AdmissionApplication!.PublicId == publicId && item.AdmissionApplication.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The admission interview was not found.");
        interview.Status = NormalizeInterviewStatus(request.Status);
        interview.Rating = request.Rating;
        interview.Notes = request.Notes?.Trim() ?? interview.Notes;
        interview.CompletedAtUtc = interview.Status is "Completed" or "No show" ? interview.CompletedAtUtc ?? DateTime.UtcNow : null;
        await db.SaveChangesAsync(cancellationToken);
        return (await GetAsync(user, publicId, cancellationToken))!;
    }

    public async Task<AdmissionDetailResponse> VerifyRequirementAsync(ClaimsPrincipal user, Guid publicId, Guid requirementPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var requirement = await db.ApplicationRequirements
            .Include(item => item.AdmissionApplication)
            .Include(item => item.AdmissionRequirement)
            .SingleOrDefaultAsync(item => item.AdmissionApplication!.PublicId == publicId
                && item.AdmissionRequirement!.PublicId == requirementPublicId
                && item.AdmissionRequirement.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The admission requirement was not found.");

        requirement.Status = "Verified";
        requirement.VerifiedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (await GetAsync(user, publicId, cancellationToken))!;
    }

    public async Task<AdmissionDetailResponse> DecideAsync(ClaimsPrincipal user, Guid publicId, DecideAdmissionRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        var application = await db.AdmissionApplications
            .Include(item => item.Applicant)
            .Include(item => item.Program)
            .Include(item => item.Campus)
            .Include(item => item.Requirements)
                .ThenInclude(item => item.AdmissionRequirement)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The admission application was not found.");

        var decision = request.Decision.Trim();
        if (decision is "Accepted" or "ConditionallyAccepted"
            && application.Requirements.Any(item => item.AdmissionRequirement!.IsRequired && item.Status != "Verified"))
        {
            throw new InvalidOperationException("All required admission documents must be verified before accepting an applicant.");
        }

        Student? convertedStudent = null;
        if (decision is "Accepted" or "ConditionallyAccepted")
        {
            convertedStudent = application.ConvertedStudentId.HasValue
                ? await db.Students.SingleOrDefaultAsync(student => student.Id == application.ConvertedStudentId.Value && student.Program!.InstitutionId == institutionId, cancellationToken)
                : await db.Students.SingleOrDefaultAsync(student => student.Email == application.Applicant!.Email && student.Program!.InstitutionId == institutionId, cancellationToken);

            if (convertedStudent is null)
            {
                convertedStudent = new Student
                {
                    CampusId = application.CampusId,
                    ProgramId = application.ProgramId,
                    CurriculumVersionId = await db.CurriculumVersions.Where(item => item.ProgramId == application.ProgramId && item.IsCurrent)
                        .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken),
                    StudentNumber = await GenerateStudentNumberAsync(cancellationToken),
                    FirstName = application.Applicant!.FirstName,
                    LastName = application.Applicant.LastName,
                    Email = application.Applicant.Email,
                    YearLevel = "1st year",
                    Status = "Active",
                };
                db.Students.Add(convertedStudent);
                await db.SaveChangesAsync(cancellationToken);
            }

            application.ConvertedStudentId = convertedStudent.Id;
        }

        application.Status = decision;
        if (application.Applicant?.AccountId is long recipientId)
            await notifications.QueueAsync(institutionId, recipientId, $"admission:{application.PublicId}:{decision}", "Admission decision",
                "An admission decision is available in the applicant portal.", cancellationToken);
        db.AdmissionDecisions.Add(new AdmissionDecision { AdmissionApplicationId = application.Id, Decision = decision, Reason = request.Reason?.Trim() });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await GetAsync(user, publicId, cancellationToken))!;
    }

    private async Task<string> GenerateStudentNumberAsync(CancellationToken cancellationToken)
    {
        string studentNumber;
        do
        {
            studentNumber = $"{DateTime.UtcNow.Year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        }
        while (await db.Students.AnyAsync(student => student.StudentNumber == studentNumber, cancellationToken));

        return studentNumber;
    }

    public async Task<ApplicantApplicationResponse> GetApplicantApplicationAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var application = await ScopedApplications(user).AsNoTracking().Where(item => item.PublicId == publicId)
            .Select(item => new
            {
                item.PublicId,
                item.ApplicationNumber,
                item.Status,
                Requirements = item.Requirements.OrderBy(row => row.AdmissionRequirement!.Name)
                    .Select(row => new ApplicantRequirementStatus(row.AdmissionRequirement!.Name, row.AdmissionRequirement.IsRequired, row.Status)).ToList(),
                Documents = item.Documents.OrderByDescending(row => row.SubmittedAtUtc)
                    .Select(row => new ApplicantFileStatus(row.PublicId, row.FileName, row.Status, row.Content != null)).ToList(),
                Exams = item.Exams.Select(row => new ApplicantAppointment(row.ExamType, row.ScheduledAtUtc, row.Status)).ToList(),
                Interviews = item.Interviews.Select(row => new ApplicantAppointment("Interview", row.ScheduledAtUtc, row.Status)).ToList(),
            }).SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("The application was not found.");
        return new(application.PublicId, application.ApplicationNumber, application.Status, application.Requirements,
            application.Documents, application.Exams.Concat(application.Interviews).OrderBy(row => row.ScheduledAt).ToArray());
    }

    public const int MaxDocumentBytes = 8 * 1024 * 1024;

    public async Task<ApplicantFileStatus> UploadDocumentAsync(ClaimsPrincipal user, Guid applicationPublicId, string documentType, IFormFile file, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(documentType) || documentType.Trim().Length > 100)
            throw new InvalidOperationException("Select a document type of up to 100 characters.");
        if (file.Length is <= 0 or > MaxDocumentBytes)
            throw new InvalidOperationException("Upload a PDF, JPEG or PNG of up to 8 MB.");

        var application = await ScopedApplications(user).SingleOrDefaultAsync(item => item.PublicId == applicationPublicId, cancellationToken)
            ?? throw new KeyNotFoundException("The application was not found.");
        if (user.IsInRole("applicant") && application.Status is "Accepted" or "Rejected")
            throw new InvalidOperationException("Uploads are closed for this application.");

        await using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, cancellationToken);
        var content = buffer.ToArray();
        var mediaType = GetDocumentType(content);
        var extension = mediaType switch { "application/pdf" => ".pdf", "image/png" => ".png", _ => ".jpg" };
        var name = Path.GetFileNameWithoutExtension(file.FileName.Replace('\\', '/'));
        name = new string(name.Where(character => char.IsLetterOrDigit(character) || character is '-' or '_' or ' ').Take(100).ToArray()).Trim();
        var displayName = (name.Length == 0 ? "document" : name) + extension;
        var type = documentType.Trim();
        var document = await db.AdmissionDocuments.SingleOrDefaultAsync(item => item.AdmissionApplicationId == application.Id
            && item.DocumentType == type && item.FileName == displayName, cancellationToken);
        if (document?.Status == "Verified") throw new InvalidOperationException("A verified document cannot be replaced.");
        if (document is null)
        {
            document = new AdmissionDocument { AdmissionApplicationId = application.Id, DocumentType = type, FileName = displayName };
            db.AdmissionDocuments.Add(document);
        }
        document.Content = content;
        document.ContentType = mediaType;
        document.Status = "Submitted";
        document.VerifiedAtUtc = null;
        document.SubmittedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return new(document.PublicId, document.FileName, document.Status, true);
    }

    public async Task<PrivateAdmissionFile> DownloadDocumentAsync(ClaimsPrincipal user, Guid applicationPublicId, Guid filePublicId, CancellationToken cancellationToken)
    {
        var applications = ScopedApplications(user).Where(item => item.PublicId == applicationPublicId);
        return await db.AdmissionDocuments.AsNoTracking().Where(item => item.PublicId == filePublicId && item.Content != null
            && applications.Any(application => application.Id == item.AdmissionApplicationId))
            .Select(item => new PrivateAdmissionFile(item.FileName, item.ContentType!, item.Content!)).SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("The requested file was not found.");
    }

    private IQueryable<AdmissionApplication> ScopedApplications(ClaimsPrincipal user)
    {
        var institutionId = RequireInstitutionId(user);
        var applications = db.AdmissionApplications.Where(item => item.Program!.InstitutionId == institutionId);
        if (!user.IsInRole("applicant")) return applications;

        Guid.TryParse(user.FindFirstValue("sub"), out var publicId);
        return applications.Where(item => item.Applicant!.InstitutionId == institutionId && item.Applicant.Account!.PublicId == publicId);
    }

    private static string GetDocumentType(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith("%PDF-"u8) && bytes.LastIndexOf("%%EOF"u8) >= Math.Max(0, bytes.Length - 1024)) return "application/pdf";
        if (bytes.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) && bytes.EndsWith(new byte[] { 73, 69, 78, 68, 174, 66, 96, 130 })) return "image/png";
        if (bytes.StartsWith(new byte[] { 255, 216, 255 }) && bytes.EndsWith(new byte[] { 255, 217 })) return "image/jpeg";
        throw new InvalidOperationException("The file content does not match a supported PDF, PNG or JPEG.");
    }

    private async Task<AdmissionApplication> FindApplicationAsync(Guid publicId, long institutionId, CancellationToken cancellationToken) =>
        await db.AdmissionApplications.SingleOrDefaultAsync(item => item.PublicId == publicId && item.Program!.InstitutionId == institutionId, cancellationToken)
        ?? throw new KeyNotFoundException("The admission application was not found in the authorized scope.");

    private static string NormalizeDocumentStatus(string status) => status.Trim() switch
    {
        var value when value.Equals("Verified", StringComparison.OrdinalIgnoreCase) => "Verified",
        var value when value.Equals("Rejected", StringComparison.OrdinalIgnoreCase) => "Rejected",
        _ => "Submitted",
    };

    private static string NormalizeExamStatus(string status) => status.Trim() switch
    {
        var value when value.Equals("Completed", StringComparison.OrdinalIgnoreCase) => "Completed",
        var value when value.Equals("Failed", StringComparison.OrdinalIgnoreCase) => "Failed",
        var value when value.Equals("No show", StringComparison.OrdinalIgnoreCase) => "No show",
        _ => "Scheduled",
    };

    private static string NormalizeInterviewStatus(string status) => status.Trim() switch
    {
        var value when value.Equals("Completed", StringComparison.OrdinalIgnoreCase) => "Completed",
        var value when value.Equals("No show", StringComparison.OrdinalIgnoreCase) => "No show",
        _ => "Scheduled",
    };

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");
}
