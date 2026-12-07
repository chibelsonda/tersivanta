using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Enrollments.Entities;
using Tersivanta.Api.Features.Enrollments.Responses;

namespace Tersivanta.Api.Features.Enrollments.Services;

public sealed class EnrollmentService(AppDbContext db)
{
    public async Task<EnrollmentOptionsResponse> GetOptionsAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var term = await db.AcademicTerms.AsNoTracking().Where(x => x.IsCurrent && x.InstitutionId == institutionId).Select(x => new EnrollmentTermResponse(x.PublicId, x.Label)).FirstOrDefaultAsync(cancellationToken);
        var students = await db.Students.AsNoTracking().Where(x => x.Program!.InstitutionId == institutionId).OrderBy(x => x.LastName).Select(x => new EnrollmentStudentOptionResponse(x.PublicId, x.StudentNumber, x.FirstName + " " + x.LastName, x.Program!.Code)).ToListAsync(cancellationToken);
        var offerings = term is null ? [] : await db.ClassOfferings.AsNoTracking().Where(x => x.AcademicTerm!.IsCurrent && x.AcademicTerm.InstitutionId == institutionId).OrderBy(x => x.SectionCode).Select(x => new EnrollmentOfferingResponse(x.PublicId, x.SectionCode, x.Subject!.Code, x.Subject.Title, x.Subject.Units, x.Capacity, x.Capacity - x.ReservedSeats, x.MeetingDays, x.StartTime, x.EndTime, x.RoomCode, x.InstructorName)).ToListAsync(cancellationToken);
        return new(term, students, offerings);
    }

    public async Task<EnrollmentResponse> CreateDraftAsync(ClaimsPrincipal user, Guid studentPublicId, Guid termPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var student = await db.Students.SingleOrDefaultAsync(x => x.PublicId == studentPublicId && x.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Student was not found in the authorized scope.");
        var term = await db.AcademicTerms.SingleOrDefaultAsync(x => x.PublicId == termPublicId && x.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Academic term was not found.");
        var existing = await db.Enrollments
            .Include(x => x.Items)
            .ThenInclude(x => x.ClassOffering)
            .SingleOrDefaultAsync(x => x.StudentId == student.Id && x.AcademicTermId == term.Id, cancellationToken);
        if (existing is not null) return ToResponse(existing, student, term);
        var enrollment = new Enrollment { StudentId = student.Id, AcademicTermId = term.Id };
        db.Enrollments.Add(enrollment);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(enrollment, student, term);
    }

    public async Task<EnrollmentResponse?> GetAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var enrollment = await db.Enrollments.Include(x => x.Student).Include(x => x.AcademicTerm).Include(x => x.Items).ThenInclude(x => x.ClassOffering).ThenInclude(x => x!.Subject).AsNoTracking().SingleOrDefaultAsync(x => x.PublicId == publicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken);
        return enrollment is null ? null : ToResponse(enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    public async Task<EnrollmentResponse> AddItemAsync(ClaimsPrincipal user, Guid publicId, Guid offeringPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var enrollment = await db.Enrollments.Include(x => x.Student).Include(x => x.AcademicTerm).Include(x => x.Items).SingleOrDefaultAsync(x => x.PublicId == publicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment draft was not found.");
        if (enrollment.Status != "Draft") throw new InvalidOperationException("Only draft enrollments can be changed.");
        var offering = await db.ClassOfferings.Include(x => x.Subject).Include(x => x.AcademicTerm).SingleOrDefaultAsync(x => x.PublicId == offeringPublicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Class offering was not found.");
        if (offering.AcademicTermId != enrollment.AcademicTermId) throw new InvalidOperationException("The offering is not part of the enrollment term.");
        if (enrollment.Items.Any(x => x.ClassOfferingId == offering.Id)) return ToResponse(enrollment, enrollment.Student!, enrollment.AcademicTerm!);
        if (offering.ReservedSeats >= offering.Capacity) throw new InvalidOperationException("This class has no available seats.");
        enrollment.Items.Add(new EnrollmentItem { ClassOfferingId = offering.Id, ClassOffering = offering, Units = offering.Subject!.Units });
        enrollment.TotalUnits += offering.Subject.Units;
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    public async Task<EnrollmentResponse> RemoveItemAsync(ClaimsPrincipal user, Guid publicId, Guid itemPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var enrollment = await db.Enrollments.Include(x => x.Student).Include(x => x.AcademicTerm).Include(x => x.Items).ThenInclude(x => x.ClassOffering).SingleOrDefaultAsync(x => x.PublicId == publicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment draft was not found.");
        if (enrollment.Status != "Draft") throw new InvalidOperationException("Only draft enrollments can be changed.");
        var item = enrollment.Items.SingleOrDefault(x => x.PublicId == itemPublicId)
            ?? throw new KeyNotFoundException("Enrollment item was not found.");
        enrollment.Items.Remove(item);
        enrollment.TotalUnits -= item.Units;
        db.EnrollmentItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    public async Task<EnrollmentValidationResponse> ValidateAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var enrollment = await db.Enrollments.Include(x => x.Items).ThenInclude(x => x.ClassOffering).ThenInclude(x => x!.Subject).ThenInclude(x => x!.Prerequisites).ThenInclude(x => x.PrerequisiteSubject).SingleOrDefaultAsync(x => x.PublicId == publicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment draft was not found.");
        return await ToValidationResponseAsync(enrollment, cancellationToken);
    }

    public async Task<EnrollmentResponse> SubmitAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var enrollment = await LoadEnrollmentAsync(publicId, institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment draft was not found.");
        if (enrollment.Status != "Draft") throw new InvalidOperationException("Only draft enrollments can be submitted.");
        var validation = await ToValidationResponseAsync(enrollment, cancellationToken);
        if (!validation.IsValid) throw new InvalidOperationException(string.Join(" ", validation.Issues.Select(issue => issue.Message)));
        enrollment.Status = "Submitted";
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    public async Task<EnrollmentResponse> ApproveAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        EnsureRegistrarOrAdministrator(user);
        var institutionId = RequireInstitutionId(user);
        var enrollment = await LoadEnrollmentAsync(publicId, institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment was not found.");
        if (enrollment.Status != "Submitted") throw new InvalidOperationException("Only submitted enrollments can be approved.");
        enrollment.Status = "Approved";
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    public async Task<EnrollmentResponse> ConfirmAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var enrollment = await db.Enrollments.Include(x => x.Student).Include(x => x.AcademicTerm).Include(x => x.Items).ThenInclude(x => x.ClassOffering).ThenInclude(x => x!.Subject).ThenInclude(x => x!.Prerequisites).ThenInclude(x => x.PrerequisiteSubject).SingleOrDefaultAsync(x => x.PublicId == publicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment draft was not found.");
        if (enrollment.Status is "Confirmed" or "Cancelled") return ToResponse(enrollment, enrollment.Student!, enrollment.AcademicTerm!);
        if (enrollment.Status == "Submitted") throw new InvalidOperationException("This enrollment is awaiting registrar approval.");
        var validation = await ToValidationResponseAsync(enrollment, cancellationToken);
        if (!validation.IsValid) throw new InvalidOperationException(string.Join(" ", validation.Issues.Select(issue => issue.Message)));
        foreach (var item in enrollment.Items)
        {
            var offering = item.ClassOffering ?? throw new InvalidOperationException("Class offering is unavailable.");
            if (offering.ReservedSeats >= offering.Capacity) throw new InvalidOperationException($"Class {offering.SectionCode} has no available seats.");
            offering.ReservedSeats++;
            offering.RowVersion = Guid.NewGuid().ToByteArray();
        }
        enrollment.Status = "Confirmed";
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");

    private async Task<Enrollment?> LoadEnrollmentAsync(Guid publicId, long institutionId, CancellationToken cancellationToken) =>
        await db.Enrollments
            .Include(x => x.Student)
            .Include(x => x.AcademicTerm)
            .Include(x => x.Items)
                .ThenInclude(x => x.ClassOffering)
                    .ThenInclude(x => x!.Subject)
                        .ThenInclude(x => x!.Prerequisites)
                            .ThenInclude(x => x.PrerequisiteSubject)
            .SingleOrDefaultAsync(x => x.PublicId == publicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken);

    private async Task<EnrollmentValidationResponse> ToValidationResponseAsync(Enrollment enrollment, CancellationToken cancellationToken)
    {
        var issues = new List<EnrollmentValidationIssue>();
        if (enrollment.Status != "Draft")
            issues.Add(new("status", "Only draft enrollments can be validated."));
        if (enrollment.Items.Count == 0)
            issues.Add(new("empty", "At least one class offering is required before confirmation."));

        foreach (var item in enrollment.Items)
        {
            var offering = item.ClassOffering;
            if (offering is null)
            {
                issues.Add(new("offering_missing", "One selected class offering is no longer available."));
                continue;
            }
            if (offering.ReservedSeats >= offering.Capacity)
                issues.Add(new("capacity", $"Class {offering.SectionCode} has no available seats."));

            var prerequisites = offering.Subject?.Prerequisites ?? [];
            if (prerequisites.Count == 0) continue;
            var prerequisiteSubjectIds = prerequisites.Select(prerequisite => prerequisite.PrerequisiteSubjectId).ToArray();
            var passedSubjectIds = await db.GradeRecords
                .Where(record => record.StudentId == enrollment.StudentId
                    && record.Status == "Published"
                    && record.Grade >= 75
                    && prerequisiteSubjectIds.Contains(record.ClassOffering!.SubjectId))
                .Select(record => record.ClassOffering!.SubjectId)
                .Distinct()
                .ToListAsync(cancellationToken);
            foreach (var prerequisite in prerequisites.Where(prerequisite => !passedSubjectIds.Contains(prerequisite.PrerequisiteSubjectId)))
            {
                issues.Add(new(
                    "prerequisite",
                    $"{offering.Subject?.Code ?? offering.SectionCode} requires {prerequisite.PrerequisiteSubject?.Code ?? "a prerequisite subject"} with a published passing grade."));
            }
        }

        for (var index = 0; index < enrollment.Items.Count; index++)
        {
            var left = enrollment.Items.ElementAt(index).ClassOffering;
            if (left?.StartTime is null || left.EndTime is null) continue;
            for (var nextIndex = index + 1; nextIndex < enrollment.Items.Count; nextIndex++)
            {
                var right = enrollment.Items.ElementAt(nextIndex).ClassOffering;
                if (right?.StartTime is null || right.EndTime is null || !HasCommonMeetingDay(left.MeetingDays, right.MeetingDays)) continue;
                if (left.StartTime < right.EndTime && right.StartTime < left.EndTime)
                    issues.Add(new("schedule_conflict", $"Classes {left.SectionCode} and {right.SectionCode} overlap on the selected schedule."));
            }
        }

        return new(enrollment.PublicId, issues.Count == 0, enrollment.TotalUnits, issues);
    }

    private static void EnsureRegistrarOrAdministrator(ClaimsPrincipal user)
    {
        var role = user.FindFirstValue(ClaimTypes.Role);
        if (!string.Equals(role, "registrar", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only registrars or administrators can approve enrollments.");
    }

    private static bool HasCommonMeetingDay(string left, string right) =>
        left.Where(char.IsLetter).Any(day => right.Any(other => char.ToUpperInvariant(day) == char.ToUpperInvariant(other)));

    private static EnrollmentResponse ToResponse(Enrollment enrollment, Features.Students.Entities.Student student, Features.Institution.Entities.AcademicTerm term) => new(
        enrollment.PublicId,
        enrollment.Status,
        student.FirstName + " " + student.LastName,
        student.StudentNumber,
        term.Label,
        enrollment.TotalUnits,
        enrollment.Items.Select(item => new EnrollmentItemResponse(item.PublicId, item.ClassOffering?.PublicId ?? Guid.Empty, item.ClassOffering?.SectionCode, item.Units)).ToArray());
}
