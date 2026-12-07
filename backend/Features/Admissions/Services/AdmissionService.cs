using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Admissions.Entities;
using Tersivanta.Api.Features.Admissions.Requests;
using Tersivanta.Api.Features.Admissions.Responses;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Admissions.Services;

public sealed class AdmissionService(AppDbContext db)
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
                    .Select(document => new AdmissionDocumentResponse(document.PublicId, document.DocumentType, document.FileName, document.Status, document.Notes, document.SubmittedAtUtc, document.VerifiedAtUtc))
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
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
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
                ? await db.Students.SingleAsync(student => student.Id == application.ConvertedStudentId.Value, cancellationToken)
                : await db.Students.SingleOrDefaultAsync(student => student.Email == application.Applicant!.Email, cancellationToken);

            if (convertedStudent is null)
            {
                convertedStudent = new Student
                {
                    CampusId = application.CampusId,
                    ProgramId = application.ProgramId,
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
