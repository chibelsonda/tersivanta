using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Notifications.Services;
using Tersivanta.Api.Features.Admissions.Entities;
using Tersivanta.Api.Features.Admissions.Requests;
using Tersivanta.Api.Features.Admissions.Responses;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Admissions.Services;

public sealed class AdmissionService(AppDbContext db, NotificationService notifications, AdmissionConfigurationService configuration)
{
    public async Task<PagedResponse<AdmissionListItemResponse>> ListAsync(ClaimsPrincipal user, int page, int pageSize, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        page = Math.Clamp(page, 1, int.MaxValue / 100);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.AdmissionApplications
            .AsNoTracking()
            .Where(application => application.Program!.InstitutionId == institutionId && application.Applicant!.InstitutionId == institutionId
                && application.Campus!.InstitutionId == institutionId);
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(application => application.SubmittedAtUtc).ThenByDescending(application => application.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(application => new AdmissionListItemResponse(
                application.PublicId,
                application.Applicant!.FirstName + " " + application.Applicant.LastName,
                application.ApplicationNumber,
                application.Program!.Code + " · " + application.Program.Name,
                application.Type,
                application.SubmittedAtUtc,
                application.Status,
                application.RecommendedAtUtc))
            .ToListAsync(cancellationToken);

        return new(items, total);
    }

    public async Task<AdmissionDetailResponse?> GetAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var actorPublicId = InstitutionAccess.RequireAccountPublicId(user);
        return await db.AdmissionApplications
            .AsNoTracking()
            .Where(application => application.PublicId == publicId && application.Program!.InstitutionId == institutionId
                && application.Applicant!.InstitutionId == institutionId && application.Campus!.InstitutionId == institutionId)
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
                    .OrderBy(requirement => requirement.Code)
                    .Select(requirement => new AdmissionRequirementResponse(
                        requirement.AdmissionRequirement!.PublicId,
                        requirement.Code,
                        requirement.Name,
                        requirement.IsRequired,
                        requirement.Status,
                        requirement.VerifiedAtUtc,
                        requirement.VerificationNote))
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
                    .ToList(),
                application.ConvertedStudent == null ? null : application.ConvertedStudent.PublicId,
                application.AcademicTerm == null ? null : application.AcademicTerm.Label,
                application.Decisions.OrderByDescending(decision => decision.DecidedAtUtc).ThenByDescending(decision => decision.Id)
                    .Select(decision => new AdmissionDecisionResponse(decision.Decision, decision.Reason, decision.DecidedAtUtc)).ToList(),
                application.RecommendedAtUtc,
                application.RecommendedByPublicId == actorPublicId))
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
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var application = await FindApplicationAsync(publicId, institutionId, cancellationToken);
        var document = await db.AdmissionDocuments.SingleOrDefaultAsync(item => item.PublicId == documentPublicId && item.AdmissionApplicationId == application.Id, cancellationToken)
            ?? throw new KeyNotFoundException("The admission document was not found.");
        var status = NormalizeDocumentStatus(request.Status);
        if (document.Status != status)
        {
            if (IsClosed(application))
                throw new InvalidOperationException("Document decisions are closed for this application.");
            if (status == "Verified" && document.Content == null)
                throw new InvalidOperationException("Upload the document before marking the file verified. Record an in-person check against the requirement when no upload is available.");
            if (status != "Verified")
            {
                var requirements = await db.ApplicationRequirements.Where(item => item.AdmissionApplicationId == application.Id && item.EvidenceDocumentId == document.Id)
                    .ToListAsync(cancellationToken);
                if (requirements.Any(requirement => requirement.IsRequired)) application.ClearAcceptanceRecommendation();
                foreach (var requirement in requirements)
                {
                    requirement.Status = "Pending";
                    requirement.VerifiedAtUtc = null;
                    requirement.EvidenceDocumentId = null;
                    requirement.VerificationNote = null;
                }
            }
        }
        document.Status = status;
        document.Notes = request.Notes?.Trim() ?? document.Notes;
        document.VerifiedAtUtc = document.Status == "Verified" ? document.VerifiedAtUtc ?? DateTime.UtcNow : null;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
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

    public async Task<AdmissionDetailResponse> VerifyRequirementAsync(ClaimsPrincipal user, Guid publicId, Guid requirementPublicId, string? note, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var application = await FindApplicationAsync(publicId, institutionId, cancellationToken);
        var requirement = await db.ApplicationRequirements
            .SingleOrDefaultAsync(item => item.AdmissionApplicationId == application.Id
                && item.AdmissionRequirement!.PublicId == requirementPublicId
                && item.AdmissionRequirement.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The admission requirement was not found.");

        if (requirement.Status == "Verified") return (await GetAsync(user, publicId, cancellationToken))!;
        if (IsClosed(application)) throw new InvalidOperationException("Requirements are closed for this application.");

        var code = requirement.Code.ToLowerInvariant();
        var name = requirement.Name.ToLowerInvariant();
        var evidenceId = await db.AdmissionDocuments.Where(item => item.AdmissionApplicationId == application.Id
                && item.Status == "Verified" && item.Content != null
                && (item.DocumentType.ToLower() == code || item.DocumentType.ToLower() == name))
            .OrderByDescending(item => item.VerifiedAtUtc).ThenByDescending(item => item.Id)
            .Select(item => (long?)item.Id).FirstOrDefaultAsync(cancellationToken);
        if (evidenceId is null && string.IsNullOrWhiteSpace(note))
            throw new InvalidOperationException("Verify a matching upload first, or record an in-person verification note.");

        requirement.Status = "Verified";
        requirement.VerifiedAtUtc = DateTime.UtcNow;
        requirement.EvidenceDocumentId = evidenceId;
        requirement.VerificationNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await GetAsync(user, publicId, cancellationToken))!;
    }

    public async Task<AdmissionDetailResponse> RecommendAcceptanceAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var actorPublicId = InstitutionAccess.RequireAccountPublicId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var application = await FindApplicationAsync(publicId, institutionId, cancellationToken);
        if (IsClosed(application)) throw new InvalidOperationException("This application already has a final decision.");
        if (application.RecommendedByPublicId is not null)
            return (await GetAsync(user, publicId, cancellationToken))!;
        if (!await db.Institutions.AnyAsync(item => item.Id == institutionId && item.RequireAdmissionRecommendation, cancellationToken))
            throw new InvalidOperationException("This institution does not require a recommendation for acceptance.");
        if (await db.ApplicationRequirements.AnyAsync(item => item.AdmissionApplicationId == application.Id
            && item.IsRequired && item.Status != "Verified", cancellationToken))
            throw new InvalidOperationException("Verify all required documents before recommending acceptance.");

        application.RecommendedByPublicId = actorPublicId;
        application.RecommendedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await GetAsync(user, publicId, cancellationToken))!;
    }

    public async Task<AdmissionDetailResponse> DecideAsync(ClaimsPrincipal user, Guid publicId, DecideAdmissionRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var decision = request.CanonicalDecision ?? throw new InvalidOperationException("Invalid admission decision.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var application = await db.AdmissionApplications
            .Include(item => item.Applicant)
            .Include(item => item.Requirements)
            .SingleOrDefaultAsync(item => item.PublicId == publicId
                && item.Program!.InstitutionId == institutionId && item.Applicant!.InstitutionId == institutionId
                && item.Campus!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The admission application was not found.");

        if (string.Equals(application.Status, decision, StringComparison.OrdinalIgnoreCase) && (decision != "Accepted" || application.ConvertedStudentId != null))
            return (await GetAsync(user, publicId, cancellationToken))!;
        if (IsClosed(application) || (application.ConvertedStudentId != null && decision != "Accepted"))
            throw new InvalidOperationException("This application already has a final decision or a linked student.");

        if (decision == "Accepted")
        {
            if (application.Requirements.Any(item => item.IsRequired && item.Status != "Verified"))
                throw new InvalidOperationException("All required admission documents must be verified before accepting an applicant.");

            if (await db.Institutions.AnyAsync(item => item.Id == institutionId && item.RequireAdmissionRecommendation, cancellationToken))
            {
                if (application.RecommendedByPublicId is null)
                    throw new InvalidOperationException("An acceptance recommendation is required before the final decision.");
                if (application.RecommendedByPublicId == InstitutionAccess.RequireAccountPublicId(user))
                    throw new InvalidOperationException("A different staff member must record final acceptance.");
            }

            if (application.AcademicTermId is null)
                application.AcademicTermId = await db.AcademicTerms.Where(term => term.InstitutionId == institutionId && term.IsCurrent)
                    .Select(term => (long?)term.Id).SingleOrDefaultAsync(cancellationToken)
                    ?? throw new InvalidOperationException("Set a current academic term before accepting an application without an assigned term.");

            await configuration.EnsureSeatAvailableAsync(application, institutionId, cancellationToken);
            application.ConvertedStudent = await FindOrCreateStudentAsync(application, institutionId, cancellationToken);
        }
        else
        {
            application.ClearAcceptanceRecommendation();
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

    private async Task<Student> FindOrCreateStudentAsync(AdmissionApplication application, long institutionId, CancellationToken cancellationToken)
    {
        var applicant = application.Applicant!;
        var email = applicant.Email.Trim().ToLowerInvariant();

        // Check the whole institution so a campus-scoped decision cannot create a duplicate.
        var students = db.Students.IgnoreQueryFilters().Where(student => student.Program!.InstitutionId == institutionId);
        var matches = await students.Where(student => application.ConvertedStudentId != null
                ? student.Id == application.ConvertedStudentId
                : student.Email.ToLower() == email)
            .Take(2).ToListAsync(cancellationToken);
        if (matches.Count > 1 || (application.ConvertedStudentId != null && matches.Count != 1)
            || matches.Any(student => student.CampusId != application.CampusId || student.ProgramId != application.ProgramId
                || !string.Equals(student.Email, email, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("A student record conflict needs registrar review before this application can be accepted.");
        if (matches.Count == 1) return matches[0];

        return new Student
        {
            CampusId = application.CampusId,
            ProgramId = application.ProgramId,
            CurriculumVersionId = await db.CurriculumVersions.Where(item => item.ProgramId == application.ProgramId && item.IsCurrent)
                .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken),
            StudentNumber = await GenerateStudentNumberAsync(cancellationToken),
            FirstName = applicant.FirstName,
            LastName = applicant.LastName,
            Email = email,
            YearLevel = "1st year",
            Status = "Active",
        };
    }

    private static bool IsClosed(AdmissionApplication application) =>
        string.Equals(application.Status, "Rejected", StringComparison.OrdinalIgnoreCase)
        || (string.Equals(application.Status, "Accepted", StringComparison.OrdinalIgnoreCase) && application.ConvertedStudentId != null);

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
                CanActivateStudent = item.Status == "Accepted" && item.ConvertedStudentId != null,
                RequiresMfa = item.Applicant!.Institution!.RequireMfa,
                HasMfa = item.Applicant.Account!.MfaEnabled,
                DecisionReason = item.Decisions.OrderByDescending(row => row.DecidedAtUtc).ThenByDescending(row => row.Id)
                    .Select(row => row.Reason).FirstOrDefault(),
                Requirements = item.Requirements.OrderBy(row => row.Name)
                    .Select(row => new ApplicantRequirementStatus(row.Code, row.Name, row.IsRequired, row.Status)).ToList(),
                Documents = item.Documents.OrderByDescending(row => row.SubmittedAtUtc)
                    .Select(row => new ApplicantFileStatus(row.PublicId, row.FileName, row.Status, row.Content != null)).ToList(),
                Exams = item.Exams.Select(row => new ApplicantAppointment(row.ExamType, row.ScheduledAtUtc, row.Status)).ToList(),
                Interviews = item.Interviews.Select(row => new ApplicantAppointment("Interview", row.ScheduledAtUtc, row.Status)).ToList(),
            }).SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("The application was not found.");
        return new(application.PublicId, application.ApplicationNumber, application.Status, application.Requirements,
            application.Documents, application.Exams.Concat(application.Interviews).OrderBy(row => row.ScheduledAt).ToArray(),
            application.CanActivateStudent, application.RequiresMfa && !application.HasMfa,
            application.HasMfa || application.RequiresMfa, application.DecisionReason);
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
        if (IsClosed(application))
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
        var applications = db.AdmissionApplications.Where(item => item.Program!.InstitutionId == institutionId
            && item.Applicant!.InstitutionId == institutionId && item.Campus!.InstitutionId == institutionId);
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
        await db.AdmissionApplications.SingleOrDefaultAsync(item => item.PublicId == publicId && item.Program!.InstitutionId == institutionId
            && item.Applicant!.InstitutionId == institutionId && item.Campus!.InstitutionId == institutionId, cancellationToken)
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
