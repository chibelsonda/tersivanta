using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Graduation.Entities;
using Tersivanta.Api.Features.Graduation.Requests;
using Tersivanta.Api.Features.Graduation.Responses;

namespace Tersivanta.Api.Features.Graduation.Services;

public sealed class GraduationService(AppDbContext db)
{
    public async Task<GraduationOverviewResponse> GetOverviewAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var currentTerm = await db.AcademicTerms.AsNoTracking()
            .SingleOrDefaultAsync(term => term.InstitutionId == institutionId && term.IsCurrent, cancellationToken);
        var students = await db.Students.AsNoTracking()
            .Include(student => student.Program)
            .Where(student => student.Status == "Active" && student.Program!.InstitutionId == institutionId)
            .OrderBy(student => student.LastName)
            .ThenBy(student => student.FirstName)
            .ToListAsync(cancellationToken);
        var studentIds = students.Select(student => student.Id).ToArray();
        var nstpRecords = currentTerm is null
            ? []
            : await db.NstpRecords.AsNoTracking()
                .Include(record => record.Student)
                .Include(record => record.AcademicTerm)
                .Where(record => record.InstitutionId == institutionId
                    && record.AcademicTermId == currentTerm.Id
                    && studentIds.Contains(record.StudentId))
                .OrderBy(record => record.Component)
                .ToListAsync(cancellationToken);
        var evaluations = await db.GraduationEvaluations.AsNoTracking()
            .Include(evaluation => evaluation.Student)
            .Include(evaluation => evaluation.Program)
            .Where(evaluation => evaluation.InstitutionId == institutionId && studentIds.Contains(evaluation.StudentId))
            .ToDictionaryAsync(evaluation => evaluation.StudentId, cancellationToken);
        var approvals = await db.GraduationApprovals.AsNoTracking()
            .Where(approval => approval.InstitutionId == institutionId && studentIds.Contains(approval.StudentId))
            .OrderByDescending(approval => approval.RequestedAtUtc)
            .ToListAsync(cancellationToken);

        return new(
            currentTerm?.Label,
            students.Select(student => new GraduationStudentResponse(
                student.PublicId,
                student.StudentNumber,
                student.FirstName + " " + student.LastName,
                student.Program!.Name,
                student.YearLevel,
                nstpRecords.Where(record => record.StudentId == student.Id).Select(ToNstpResponse).ToArray(),
                evaluations.TryGetValue(student.Id, out var evaluation) ? ToEvaluationResponse(evaluation) : null,
                approvals.FirstOrDefault(approval => approval.StudentId == student.Id) is { } approval ? ToApprovalResponse(approval) : null)).ToArray());
    }

    public async Task<NstpRecordResponse> UpsertNstpAsync(ClaimsPrincipal user, Guid studentPublicId, UpsertNstpRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var term = await db.AcademicTerms.SingleOrDefaultAsync(item => item.InstitutionId == institutionId && item.IsCurrent, cancellationToken)
            ?? throw new InvalidOperationException("There is no current academic term for this institution.");
        var student = await db.Students.SingleOrDefaultAsync(item => item.PublicId == studentPublicId && item.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The student was not found in the authorized scope.");
        var component = NormalizeComponent(request.Component);
        var status = NormalizeStatus(request.Status);
        var record = await db.NstpRecords.SingleOrDefaultAsync(item => item.InstitutionId == institutionId
            && item.StudentId == student.Id
            && item.AcademicTermId == term.Id
            && item.Component == component, cancellationToken);
        if (record is null)
        {
            record = new NstpRecord
            {
                InstitutionId = institutionId,
                StudentId = student.Id,
                AcademicTermId = term.Id,
                Component = component,
            };
            db.NstpRecords.Add(record);
        }

        record.Units = request.Units;
        record.Status = status;
        record.Notes = request.Notes?.Trim() ?? "";
        record.CompletedAtUtc = status == "Completed" ? record.CompletedAtUtc ?? DateTime.UtcNow : null;
        await db.SaveChangesAsync(cancellationToken);
        return ToNstpResponse(record, student, term);
    }

    public async Task<GraduationEvaluationResponse> EvaluateAsync(ClaimsPrincipal user, Guid studentPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var student = await db.Students.Include(item => item.Program)
            .SingleOrDefaultAsync(item => item.PublicId == studentPublicId && item.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The student was not found in the authorized scope.");
        var policy = await db.Institutions.AsNoTracking().SingleAsync(item => item.Id == institutionId, cancellationToken);
        var grades = await db.GradeRecords.AsNoTracking()
            .Where(record => record.StudentId == student.Id && record.Status == "Published" && record.Grade != null)
            .OrderByDescending(record => record.PublishedAtUtc).ThenByDescending(record => record.Id)
            .Select(record => new { SubjectId = record.ClassOffering!.SubjectId, Units = record.EnrollmentItem!.Units, Grade = record.Grade!.Value })
            .ToListAsync(cancellationToken);
        var passed = grades.Where(record => policy.IsPassing(record.Grade)).DistinctBy(record => record.SubjectId).ToArray();
        var gradedUnits = passed.Sum(item => item.Units);
        var gradedIds = passed.Select(item => item.SubjectId).ToArray();
        var credits = await db.StudentSubjectCredits.Where(item => item.StudentId == student.Id && !gradedIds.Contains(item.SubjectId))
            .Select(item => new { item.SubjectId, item.Units }).ToListAsync(cancellationToken);
        var earnedUnits = gradedUnits + credits.Sum(item => item.Units);
        var passedIds = gradedIds.Concat(credits.Select(item => item.SubjectId)).ToArray();
        var missingSubjects = await db.CurriculumCourses.AsNoTracking()
            .Where(item => item.ProgramId == student.ProgramId && item.CurriculumVersionId == student.CurriculumVersionId
                && item.IsRequired && !passedIds.Contains(item.SubjectId))
            .OrderBy(item => item.Subject!.Code).Select(item => item.Subject!.Code).ToListAsync(cancellationToken);
        var nstpUnits = await db.NstpRecords.AsNoTracking()
            .Where(record => record.StudentId == student.Id && record.InstitutionId == institutionId
                && (record.Status == "Completed" || record.Status == "Credited" || record.Status == "Exempt"))
            .SumAsync(record => (decimal?)record.Units, cancellationToken) ?? 0;
        var deficiencies = new List<string>();
        if (earnedUnits < student.Program!.RequiredUnits)
            deficiencies.Add($"Requires {student.Program.RequiredUnits - earnedUnits:N2} more academic units.");
        if (missingSubjects.Count > 0)
            deficiencies.Add("Required subjects outstanding: " + string.Join(", ", missingSubjects));
        if (nstpUnits < policy.RequiredNstpUnits)
            deficiencies.Add($"Complete at least {policy.RequiredNstpUnits:N2} NSTP units.");

        if (policy.RequireGraduationClearance)
        {
            var termId = await db.AcademicTerms.Where(term => term.InstitutionId == institutionId && term.IsCurrent)
                .Select(term => (long?)term.Id).FirstOrDefaultAsync(cancellationToken);
            var clearances = await db.Clearances.Where(item => item.InstitutionId == institutionId && item.StudentId == student.Id
                && item.AcademicTermId == termId).Select(item => item.Status).ToListAsync(cancellationToken);
            if (clearances.Count == 0 || clearances.Any(status => status != "Cleared"))
                deficiencies.Add("Current-term institutional clearance is incomplete.");
            var assessments = await db.Assessments.Where(item => item.StudentId == student.Id).SumAsync(item => item.TotalAmount, cancellationToken);
            var ledger = await db.LedgerEntries.Where(item => item.StudentId == student.Id).SumAsync(item => item.Amount, cancellationToken);
            if (assessments + ledger > 0) deficiencies.Add("Financial clearance is incomplete.");
        }

        var average = gradedUnits == 0 ? (decimal?)null : decimal.Round(passed.Sum(item => item.Grade * item.Units) / gradedUnits, 2);
        var honor = deficiencies.Count == 0 && average is decimal grade && policy.HonorsGrade is decimal threshold
            && (policy.LowerGradesAreBetter ? grade <= threshold : grade >= threshold);

        var evaluation = await db.GraduationEvaluations.SingleOrDefaultAsync(item => item.InstitutionId == institutionId && item.StudentId == student.Id, cancellationToken);
        if (evaluation is null)
        {
            evaluation = new GraduationEvaluation
            {
                InstitutionId = institutionId,
                StudentId = student.Id,
                ProgramId = student.ProgramId,
            };
            db.GraduationEvaluations.Add(evaluation);
        }

        evaluation.ProgramId = student.ProgramId;
        evaluation.Status = deficiencies.Count == 0 ? "Eligible" : "Deficient";
        evaluation.RequiredUnits = student.Program.RequiredUnits;
        evaluation.EarnedUnits = earnedUnits;
        evaluation.NstpUnits = nstpUnits;
        evaluation.WeightedAverage = average;
        evaluation.HonorsEligible = honor;
        evaluation.HonorsThreshold = policy.HonorsGrade;
        evaluation.Deficiencies = string.Join("|", deficiencies);
        evaluation.EvaluatedAtUtc = DateTime.UtcNow;
        evaluation.EvaluatedByUserId = await GetUserIdAsync(user, institutionId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return ToEvaluationResponse(evaluation, student);
    }

    public async Task<GraduationApprovalResponse> RequestApprovalAsync(ClaimsPrincipal user, Guid studentPublicId, RequestGraduationApprovalRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var requesterId = await GetUserIdAsync(user, institutionId, cancellationToken)
            ?? throw new UnauthorizedAccessException("The session user was not found in the institution scope.");
        var evaluation = await db.GraduationEvaluations.SingleOrDefaultAsync(item => item.InstitutionId == institutionId && item.Student!.PublicId == studentPublicId, cancellationToken)
            ?? throw new InvalidOperationException("Evaluate the student before requesting graduation approval.");
        if (evaluation.Status != "Eligible")
        {
            throw new InvalidOperationException("Only an eligible graduation evaluation can be submitted for approval.");
        }

        var existing = await db.GraduationApprovals
            .Where(item => item.GraduationEvaluationId == evaluation.Id && item.Status == "Pending")
            .OrderByDescending(item => item.RequestedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            return ToApprovalResponse(existing);
        }

        var approval = new GraduationApproval
        {
            InstitutionId = institutionId,
            GraduationEvaluationId = evaluation.Id,
            StudentId = evaluation.StudentId,
            RequestedByUserId = requesterId,
            Notes = request.Notes?.Trim() ?? "",
        };
        db.GraduationApprovals.Add(approval);
        await db.SaveChangesAsync(cancellationToken);
        return ToApprovalResponse(approval);
    }

    public async Task<GraduationApprovalResponse> DecideApprovalAsync(ClaimsPrincipal user, Guid publicId, DecideGraduationApprovalRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var reviewerId = await GetUserIdAsync(user, institutionId, cancellationToken)
            ?? throw new UnauthorizedAccessException("The session user was not found in the institution scope.");
        var approval = await db.GraduationApprovals
            .Include(item => item.GraduationEvaluation)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The graduation approval was not found in the authorized scope.");
        if (approval.Status != "Pending")
        {
            throw new InvalidOperationException("Only pending graduation approvals can be decided.");
        }

        var decision = request.Decision.Trim();
        if (decision.Equals("Approved", StringComparison.OrdinalIgnoreCase) && approval.GraduationEvaluation?.Status != "Eligible")
        {
            throw new InvalidOperationException("Only an eligible graduation evaluation can be approved.");
        }

        approval.Status = decision;
        approval.DecisionReason = request.Reason?.Trim();
        approval.ReviewedByUserId = reviewerId;
        approval.ReviewedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return ToApprovalResponse(approval);
    }

    private static NstpRecordResponse ToNstpResponse(NstpRecord record) => ToNstpResponse(record, record.Student!, record.AcademicTerm!);

    private static NstpRecordResponse ToNstpResponse(NstpRecord record, Features.Students.Entities.Student student, Features.Institution.Entities.AcademicTerm term) => new(
        record.PublicId,
        student.PublicId,
        term.PublicId,
        term.Label,
        record.Component,
        record.Units,
        record.Status,
        record.Notes,
        record.CompletedAtUtc);

    private static GraduationEvaluationResponse ToEvaluationResponse(GraduationEvaluation evaluation) => ToEvaluationResponse(evaluation, evaluation.Student!);

    private static GraduationEvaluationResponse ToEvaluationResponse(GraduationEvaluation evaluation, Features.Students.Entities.Student student) => new(
        evaluation.PublicId,
        student.PublicId,
        student.StudentNumber,
        student.FirstName + " " + student.LastName,
        evaluation.Program?.Name ?? student.Program?.Name ?? "Unknown program",
        evaluation.Status,
        evaluation.RequiredUnits,
        evaluation.EarnedUnits,
        evaluation.NstpUnits,
        SplitDeficiencies(evaluation.Deficiencies),
        evaluation.EvaluatedAtUtc, evaluation.WeightedAverage, evaluation.HonorsEligible);

    private static IReadOnlyList<string> SplitDeficiencies(string deficiencies) => string.IsNullOrWhiteSpace(deficiencies)
        ? []
        : deficiencies.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static GraduationApprovalResponse ToApprovalResponse(GraduationApproval approval) => new(
        approval.PublicId,
        approval.Status,
        approval.Notes,
        approval.DecisionReason,
        approval.RequestedAtUtc,
        approval.ReviewedAtUtc);

    private static string NormalizeComponent(string component) => component.Trim().ToUpperInvariant();

    private static string NormalizeStatus(string status) => string.Equals(status.Trim(), "Completed", StringComparison.OrdinalIgnoreCase)
        ? "Completed"
        : "In progress";

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");

    private async Task<long?> GetUserIdAsync(ClaimsPrincipal user, long institutionId, CancellationToken cancellationToken) =>
        Guid.TryParse(user.FindFirstValue("sub"), out var publicId)
            ? await db.Users.Where(item => item.PublicId == publicId && item.InstitutionId == institutionId).Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken)
            : null;
}
