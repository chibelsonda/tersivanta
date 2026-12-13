using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Notifications.Services;
using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Faculty.Entities;
using Tersivanta.Api.Features.Faculty.Requests;
using Tersivanta.Api.Features.Faculty.Responses;

namespace Tersivanta.Api.Features.Faculty.Services;

public sealed class FacultyGradingService(AppDbContext db, NotificationService notifications)
{
    public async Task<GradingOverviewResponse> GetOverviewAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var term = await db.AcademicTerms
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.InstitutionId == institutionId && item.IsCurrent, cancellationToken);

        if (term is null)
        {
            return new(null, [], [], []);
        }

        var accessibleOfferings = AccessibleOfferings(user, institutionId);
        var accessibleOfferingIds = accessibleOfferings.Where(item => item.AcademicTermId == term.Id).Select(item => item.Id);
        var facultyOnly = user.IsInRole("faculty");
        var facultyMembers = await db.FacultyMembers
            .AsNoTracking()
            .Where(item => item.InstitutionId == institutionId && item.Status == "Active"
                && (!facultyOnly || item.Assignments.Any(assignment => accessibleOfferingIds.Contains(assignment.ClassOfferingId))))
            .OrderBy(item => item.LastName)
            .ThenBy(item => item.FirstName)
            .ToListAsync(cancellationToken);
        var workloadAssignments = await db.FacultyAssignments
            .AsNoTracking()
            .Where(item => item.ClassOffering!.AcademicTermId == term.Id)
            .Include(item => item.ClassOffering)
                .ThenInclude(item => item!.Subject)
            .ToListAsync(cancellationToken);
        var faculty = facultyMembers.Select(item => new FacultyOptionResponse(
            item.PublicId,
            item.EmployeeNumber,
            item.FirstName + " " + item.LastName,
            item.Department,
            workloadAssignments.Where(assignment => assignment.FacultyMemberId == item.Id).Sum(assignment => assignment.ClassOffering?.Subject?.Units ?? 0),
            item.WorkloadLimitUnits)).ToList();
        var offerings = await accessibleOfferings
            .AsNoTracking()
            .Where(item => item.AcademicTermId == term.Id)
            .Include(item => item.Subject)
            .Include(item => item.FacultyAssignments)
                .ThenInclude(item => item.FacultyMember)
            .OrderBy(item => item.SectionCode)
            .ToListAsync(cancellationToken);
        var enrollmentItems = await db.EnrollmentItems
            .AsNoTracking()
            .Where(item => accessibleOfferingIds.Contains(item.ClassOfferingId) && item.Enrollment!.Status == "Confirmed")
            .Include(item => item.Enrollment)
                .ThenInclude(item => item!.Student)
            .ToListAsync(cancellationToken);
        var gradeRecords = await db.GradeRecords
            .AsNoTracking()
            .Where(item => accessibleOfferingIds.Contains(item.ClassOfferingId))
            .ToListAsync(cancellationToken);
        var corrections = await db.GradeCorrections
            .AsNoTracking()
            .Where(item => accessibleOfferingIds.Contains(item.GradeRecord!.ClassOfferingId))
            .Include(item => item.GradeRecord).ThenInclude(item => item!.ClassOffering).ThenInclude(item => item!.Subject)
            .Include(item => item.GradeRecord).ThenInclude(item => item!.Student)
            .OrderByDescending(item => item.RequestedAtUtc)
            .Select(item => new GradeCorrectionResponse(
                item.PublicId,
                item.GradeRecord!.ClassOffering!.PublicId,
                item.GradeRecord.Student!.PublicId,
                item.GradeRecord.Student.FirstName + " " + item.GradeRecord.Student.LastName,
                item.GradeRecord.ClassOffering.Subject!.Code,
                item.GradeRecord.Grade ?? 0,
                item.ProposedGrade,
                item.ProposedRemarks,
                item.Reason,
                item.Status,
                item.RequestedAtUtc,
                item.DecisionReason))
            .ToListAsync(cancellationToken);

        var offeringsResponse = offerings.Select(offering =>
        {
            var assignedFaculty = offering.FacultyAssignments.FirstOrDefault()?.FacultyMember;
            var students = enrollmentItems
                .Where(item => item.ClassOfferingId == offering.Id)
                .OrderBy(item => item.Enrollment!.Student!.LastName)
                .ThenBy(item => item.Enrollment!.Student!.FirstName)
                .Select(item =>
                {
                    var grade = gradeRecords.SingleOrDefault(record => record.EnrollmentItemId == item.Id);
                    var student = item.Enrollment!.Student!;
                    return new GradebookStudentResponse(
                        student.PublicId,
                        student.StudentNumber,
                        student.FirstName + " " + student.LastName,
                        grade?.PublicId,
                        grade?.Grade,
                        grade?.Status ?? "Draft",
                        grade?.Remarks ?? "");
                })
                .ToArray();

            return new GradingOfferingResponse(
                offering.PublicId,
                offering.Subject?.Code ?? "",
                offering.Subject?.Title ?? "",
                offering.SectionCode,
                assignedFaculty?.PublicId,
                assignedFaculty is null ? "Unassigned" : assignedFaculty.FirstName + " " + assignedFaculty.LastName,
                ResolveOfferingStatus(students),
                students);
        }).ToList();

        return new(new GradingTermResponse(term.PublicId, term.Label), faculty, offeringsResponse, corrections);
    }

    public async Task<GradingOverviewResponse> AssignFacultyAsync(ClaimsPrincipal user, Guid offeringPublicId, AssignFacultyRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var offering = await db.ClassOfferings
            .Include(item => item.AcademicTerm)
            .Include(item => item.Subject)
            .Include(item => item.FacultyAssignments)
            .SingleOrDefaultAsync(item => item.PublicId == offeringPublicId && item.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The class offering was not found in the authorized scope.");
        var faculty = await db.FacultyMembers.SingleOrDefaultAsync(item => item.PublicId == request.FacultyPublicId && item.InstitutionId == institutionId && item.Status == "Active", cancellationToken)
            ?? throw new KeyNotFoundException("The faculty member was not found in the authorized scope.");
        var assignedUnits = await db.FacultyAssignments
            .Where(item => item.FacultyMemberId == faculty.Id && item.ClassOffering!.AcademicTermId == offering.AcademicTermId && item.ClassOfferingId != offering.Id)
            .Select(item => (decimal?)item.ClassOffering!.Subject!.Units)
            .SumAsync(cancellationToken) ?? 0;
        if (assignedUnits + (offering.Subject?.Units ?? 0) > faculty.WorkloadLimitUnits)
        {
            throw new InvalidOperationException($"Assigning this section would exceed the faculty workload limit of {faculty.WorkloadLimitUnits:N2} units.");
        }
        var assignment = offering.FacultyAssignments.FirstOrDefault();
        if (assignment is null)
        {
            db.FacultyAssignments.Add(new FacultyAssignment { ClassOfferingId = offering.Id, FacultyMemberId = faculty.Id });
        }
        else
        {
            assignment.FacultyMemberId = faculty.Id;
        }

        await db.SaveChangesAsync(cancellationToken);
        return await GetOverviewAsync(user, cancellationToken);
    }

    public async Task<GradeRecordResponse> SaveGradeAsync(ClaimsPrincipal user, Guid offeringPublicId, Guid studentPublicId, UpdateGradeRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var accessibleOfferingIds = AccessibleOfferings(user, institutionId).Select(item => item.Id);
        var enrollmentItem = await db.EnrollmentItems
            .Include(item => item.Enrollment)
                .ThenInclude(item => item!.Student)
            .Include(item => item.ClassOffering)
                .ThenInclude(item => item!.AcademicTerm)
            .SingleOrDefaultAsync(item => item.ClassOffering!.PublicId == offeringPublicId
                && item.Enrollment!.Status == "Confirmed"
                && item.Enrollment.Student!.PublicId == studentPublicId
                && accessibleOfferingIds.Contains(item.ClassOfferingId), cancellationToken)
            ?? throw new KeyNotFoundException("The confirmed enrollment item was not found in the authorized scope.");
        await EnsureGradeRangeAsync(institutionId, request.Grade, cancellationToken);
        var record = await db.GradeRecords.SingleOrDefaultAsync(item => item.EnrollmentItemId == enrollmentItem.Id, cancellationToken);
        if (record is not null && (record.Status is "Approved" or "Published"))
        {
            throw new InvalidOperationException("Approved or published grades cannot be edited.");
        }

        record ??= new GradeRecord
        {
            EnrollmentItemId = enrollmentItem.Id,
            ClassOfferingId = enrollmentItem.ClassOfferingId,
            StudentId = enrollmentItem.Enrollment!.Student!.Id,
        };
        record.Grade = request.Grade;
        record.Remarks = request.Remarks?.Trim() ?? "";
        record.Status = "Draft";
        record.SubmittedAtUtc = null;
        record.ApprovedAtUtc = null;
        record.PublishedAtUtc = null;
        if (record.Id == 0)
        {
            db.GradeRecords.Add(record);
        }

        await db.SaveChangesAsync(cancellationToken);
        return new(record.PublicId, studentPublicId, record.Grade.Value, record.Status, record.Remarks);
    }

    public async Task<GradeCorrectionResponse> CreateCorrectionAsync(ClaimsPrincipal user, Guid offeringPublicId, Guid studentPublicId, CreateGradeCorrectionRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var requesterId = await GetUserIdAsync(user, institutionId, cancellationToken)
            ?? throw new UnauthorizedAccessException("The session user was not found in the institution scope.");
        var accessibleOfferingIds = AccessibleOfferings(user, institutionId).Select(item => item.Id);
        var record = await db.GradeRecords
            .Include(item => item.ClassOffering).ThenInclude(item => item!.Subject)
            .Include(item => item.Student)
            .SingleOrDefaultAsync(item => item.ClassOffering!.PublicId == offeringPublicId && item.Student!.PublicId == studentPublicId && accessibleOfferingIds.Contains(item.ClassOfferingId), cancellationToken)
            ?? throw new KeyNotFoundException("The published grade was not found in the authorized scope.");
        await EnsureGradeRangeAsync(institutionId, request.ProposedGrade, cancellationToken);
        if (record.Status != "Published" || !record.Grade.HasValue)
        {
            throw new InvalidOperationException("Only a published grade can receive a correction request.");
        }

        if (await db.GradeCorrections.AnyAsync(item => item.GradeRecordId == record.Id && item.Status == "Pending", cancellationToken))
        {
            throw new InvalidOperationException("A correction request is already pending for this grade.");
        }

        var correction = new GradeCorrection
        {
            GradeRecordId = record.Id,
            RequestedByUserId = requesterId,
            ProposedGrade = request.ProposedGrade,
            ProposedRemarks = request.ProposedRemarks?.Trim() ?? "",
            Reason = request.Reason.Trim(),
        };
        db.GradeCorrections.Add(correction);
        await db.SaveChangesAsync(cancellationToken);
        return ToCorrectionResponse(correction, record);
    }

    public async Task<GradeCorrectionResponse> DecideCorrectionAsync(ClaimsPrincipal user, Guid publicId, DecideGradeCorrectionRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var reviewerId = await GetUserIdAsync(user, institutionId, cancellationToken)
            ?? throw new UnauthorizedAccessException("The session user was not found in the institution scope.");
        var correction = await db.GradeCorrections
            .Include(item => item.GradeRecord).ThenInclude(item => item!.ClassOffering).ThenInclude(item => item!.Subject)
            .Include(item => item.GradeRecord).ThenInclude(item => item!.Student)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.GradeRecord!.ClassOffering!.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The grade correction was not found in the authorized scope.");
        if (correction.Status != "Pending")
        {
            throw new InvalidOperationException("Only pending correction requests can be decided.");
        }

        var decision = request.Decision.Trim();
        correction.Status = decision;
        correction.DecisionReason = request.Reason?.Trim();
        correction.ReviewedByUserId = reviewerId;
        correction.ReviewedAtUtc = DateTime.UtcNow;
        if (decision.Equals("Approved", StringComparison.OrdinalIgnoreCase))
        {
            correction.GradeRecord!.Grade = correction.ProposedGrade;
            correction.GradeRecord.Remarks = correction.ProposedRemarks;
            correction.GradeRecord.Status = "Published";
            correction.GradeRecord.PublishedAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
        return ToCorrectionResponse(correction, correction.GradeRecord!);
    }

    public Task<GradingActionResponse> SubmitAsync(ClaimsPrincipal user, Guid offeringPublicId, CancellationToken cancellationToken) => TransitionAsync(user, offeringPublicId, "Submitted", cancellationToken);

    public Task<GradingActionResponse> ApproveAsync(ClaimsPrincipal user, Guid offeringPublicId, CancellationToken cancellationToken) => TransitionAsync(user, offeringPublicId, "Approved", cancellationToken);

    public Task<GradingActionResponse> PublishAsync(ClaimsPrincipal user, Guid offeringPublicId, CancellationToken cancellationToken) => TransitionAsync(user, offeringPublicId, "Published", cancellationToken);

    private async Task<GradingActionResponse> TransitionAsync(ClaimsPrincipal user, Guid offeringPublicId, string targetStatus, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var offering = await AccessibleOfferings(user, institutionId)
            .AsNoTracking()
            .Include(item => item.AcademicTerm)
            .SingleOrDefaultAsync(item => item.PublicId == offeringPublicId && item.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The class offering was not found in the authorized scope.");
        var itemIds = await db.EnrollmentItems
            .Where(item => item.ClassOfferingId == offering.Id && item.Enrollment!.Status == "Confirmed")
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        if (itemIds.Count == 0)
        {
            throw new InvalidOperationException("A class must have confirmed students before grades can be transitioned.");
        }

        var records = await db.GradeRecords.Where(item => item.ClassOfferingId == offering.Id && itemIds.Contains(item.EnrollmentItemId)).ToListAsync(cancellationToken);
        if (records.Count != itemIds.Count || records.Any(item => !item.Grade.HasValue))
        {
            throw new InvalidOperationException("Every confirmed student must have a grade before the gradebook can be transitioned.");
        }

        var sourceStatus = targetStatus switch
        {
            "Submitted" => "Draft",
            "Approved" => "Submitted",
            "Published" => "Approved",
            _ => throw new InvalidOperationException("Unsupported grade transition.")
        };
        if (records.All(item => item.Status == targetStatus || (targetStatus == "Published" && item.Status == "Published")))
        {
            return new(offeringPublicId, targetStatus);
        }
        if (records.Any(item => item.Status != sourceStatus))
        {
            throw new InvalidOperationException($"All grades must be {sourceStatus.ToLowerInvariant()} before they can be {targetStatus.ToLowerInvariant()}.");
        }

        var now = DateTime.UtcNow;
        foreach (var record in records)
        {
            record.Status = targetStatus;
            if (targetStatus == "Submitted") record.SubmittedAtUtc = now;
            if (targetStatus == "Approved") record.ApprovedAtUtc = now;
            if (targetStatus == "Published")
            {
                record.PublishedAtUtc = now;
                await notifications.QueueForStudentAsync(record.StudentId, $"grades:{offering.PublicId}", "Grades published",
                    "A grade was published to your student portal.", cancellationToken);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return new(offeringPublicId, targetStatus);
    }

    private static string ResolveOfferingStatus(IReadOnlyList<GradebookStudentResponse> students)
    {
        if (students.Count == 0) return "No enrollment";
        if (students.All(item => item.Status == "Published")) return "Published";
        if (students.All(item => item.Status == "Approved")) return "Approved";
        if (students.Any(item => item.Status == "Submitted")) return "Submitted";
        return "Draft";
    }

    private static GradeCorrectionResponse ToCorrectionResponse(GradeCorrection correction, GradeRecord record) => new(
        correction.PublicId,
        record.ClassOffering!.PublicId,
        record.Student!.PublicId,
        record.Student.FirstName + " " + record.Student.LastName,
        record.ClassOffering.Subject?.Code ?? "",
        record.Grade ?? 0,
        correction.ProposedGrade,
        correction.ProposedRemarks,
        correction.Reason,
        correction.Status,
        correction.RequestedAtUtc,
        correction.DecisionReason);

    private async Task<long?> GetUserIdAsync(ClaimsPrincipal user, long institutionId, CancellationToken cancellationToken) =>
        Guid.TryParse(user.FindFirstValue("sub"), out var publicId)
            ? await db.Users.Where(item => item.PublicId == publicId && item.InstitutionId == institutionId).Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken)
            : null;

    private async Task EnsureGradeRangeAsync(long institutionId, decimal grade, CancellationToken cancellationToken)
    {
        var scale = await db.Institutions.Where(item => item.Id == institutionId)
            .Select(item => new { item.GradeMinimum, item.GradeMaximum }).SingleAsync(cancellationToken);
        if (grade < scale.GradeMinimum || grade > scale.GradeMaximum)
            throw new InvalidOperationException($"Grades must be between {scale.GradeMinimum} and {scale.GradeMaximum}.");
    }

    private IQueryable<ClassOffering> AccessibleOfferings(ClaimsPrincipal user, long institutionId)
    {
        var offerings = db.ClassOfferings.Where(offering => offering.AcademicTerm!.InstitutionId == institutionId);
        if (!user.IsInRole("faculty")) return offerings;

        Guid.TryParse(user.FindFirstValue("sub"), out var userPublicId);
        var email = db.Users.Where(account => account.PublicId == userPublicId && account.InstitutionId == institutionId && account.IsActive)
            .Select(account => account.Email);
        return offerings.Where(offering => offering.FacultyAssignments.Any(assignment =>
            assignment.FacultyMember!.InstitutionId == institutionId && assignment.FacultyMember.Status == "Active"
            && email.Contains(assignment.FacultyMember.Email.ToLower())));
    }

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");
}
