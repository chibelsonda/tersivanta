using System.Data;
using System.Security.Claims;
using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Enrollments.Requests;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Notifications.Services;
using Tersivanta.Api.Features.Enrollments.Entities;
using Tersivanta.Api.Features.Enrollments.Responses;
using Tersivanta.Api.Features.Students.Entities;
using Tersivanta.Api.Features.Finance.Services;
using Tersivanta.Api.Features.Finance.Responses;
using Tersivanta.Api.Features.Administration.Services;

namespace Tersivanta.Api.Features.Enrollments.Services;

public sealed class EnrollmentService(AppDbContext db, TuitionScheduleService tuitionSchedules, NotificationService notifications, WorkflowAccessService workflow)
{
    public async Task<PagedResponse<EnrollmentReviewResponse>> ListForReviewAsync(ClaimsPrincipal user, int page, int pageSize, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var canApprove = await workflow.AllowsAsync(user, WorkflowPermissions.ApproveEnrollment, cancellationToken);
        var canConfirm = await workflow.AllowsAsync(user, WorkflowPermissions.ConfirmEnrollment, cancellationToken);
        page = Math.Clamp(page, 1, int.MaxValue / 100);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = AccessibleEnrollments(user, institutionId).AsNoTracking().Where(item => item.AcademicTerm!.IsCurrent
            && ((canApprove && item.Status == "Submitted") || (canConfirm && item.Status == "Approved")));
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query.OrderBy(item => item.CreatedAtUtc).ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(item => new EnrollmentReviewResponse(item.PublicId, item.Student!.PublicId,
                item.Student.FirstName + " " + item.Student.LastName, item.Student.StudentNumber, item.Status))
            .ToListAsync(cancellationToken);
        return new(items, total);
    }

    public async Task<EnrollmentOptionsResponse> GetOptionsAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var term = await db.AcademicTerms.AsNoTracking().Where(x => x.IsCurrent && x.InstitutionId == institutionId).Select(x => new EnrollmentTermResponse(x.PublicId, x.Label)).FirstOrDefaultAsync(cancellationToken);
        var studentOnly = user.IsInRole("student");
        var students = await AccessibleStudents(user, institutionId).AsNoTracking().Where(x => !studentOnly || x.Program!.Institution!.AllowSelfEnrollment).OrderBy(x => x.LastName).Select(x => new EnrollmentStudentOptionResponse(x.PublicId, x.StudentNumber, x.FirstName + " " + x.LastName, x.Program!.Code)).ToListAsync(cancellationToken);
        var offerings = term is null ? [] : await db.ClassOfferings.AsNoTracking().Where(x => x.AcademicTerm!.IsCurrent && x.AcademicTerm.InstitutionId == institutionId).OrderBy(x => x.SectionCode).Select(x => new EnrollmentOfferingResponse(x.PublicId, x.SectionCode, x.Subject!.Code, x.Subject.Title, x.Subject.Units, x.Capacity, x.Capacity - x.ReservedSeats, x.MeetingDays, x.StartTime, x.EndTime, x.RoomCode, x.InstructorName)).ToListAsync(cancellationToken);
        return new(term, students, offerings);
    }

    public async Task<EnrollmentResponse> CreateDraftAsync(ClaimsPrincipal user, Guid studentPublicId, Guid termPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var studentOnly = user.IsInRole("student");
        var student = await AccessibleStudents(user, institutionId)
            .SingleOrDefaultAsync(x => x.PublicId == studentPublicId && (!studentOnly || x.Program!.Institution!.AllowSelfEnrollment), cancellationToken)
            ?? throw new KeyNotFoundException("Student was not found in the authorized scope.");
        var term = await db.AcademicTerms.SingleOrDefaultAsync(x => x.PublicId == termPublicId && x.InstitutionId == institutionId && (!studentOnly || x.IsCurrent), cancellationToken)
            ?? throw new KeyNotFoundException("Academic term was not found.");
        var existing = await db.Enrollments
            .Include(x => x.Items)
            .ThenInclude(x => x.ClassOffering)
            .SingleOrDefaultAsync(x => x.StudentId == student.Id && x.AcademicTermId == term.Id, cancellationToken);
        if (existing is not null) return ToResponse(user, existing, student, term);
        var enrollment = new Enrollment { StudentId = student.Id, AcademicTermId = term.Id };
        db.Enrollments.Add(enrollment);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(user, enrollment, student, term);
    }

    public async Task<EnrollmentResponse?> GetAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var enrollment = await AccessibleEnrollments(user, institutionId).Include(x => x.Student).Include(x => x.AcademicTerm).Include(x => x.Items).ThenInclude(x => x.ClassOffering).ThenInclude(x => x!.Subject).AsNoTracking().SingleOrDefaultAsync(x => x.PublicId == publicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken);
        return enrollment is null ? null : ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    public async Task<EnrollmentResponse> AddItemAsync(ClaimsPrincipal user, Guid publicId, Guid offeringPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await EnsureSelfEnrollmentEnabledAsync(user, institutionId, cancellationToken);
        var enrollment = await AccessibleEnrollments(user, institutionId).Include(x => x.Student).Include(x => x.AcademicTerm).Include(x => x.Items).ThenInclude(x => x.ClassOffering).SingleOrDefaultAsync(x => x.PublicId == publicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment draft was not found.");
        if (enrollment.Status != "Draft" || (user.IsInRole("student") && enrollment.AcademicTerm?.IsCurrent != true))
            throw new InvalidOperationException("This enrollment cannot be changed.");
        var offering = await db.ClassOfferings.Include(x => x.Subject).Include(x => x.AcademicTerm).SingleOrDefaultAsync(x => x.PublicId == offeringPublicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Class offering was not found.");
        if (offering.AcademicTermId != enrollment.AcademicTermId || (offering.CampusId is long campusId && campusId != enrollment.Student!.CampusId))
            throw new InvalidOperationException("The offering is outside the student’s term or campus.");
        if (enrollment.Items.Any(x => x.ClassOfferingId == offering.Id)) return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
        if (enrollment.Items.Any(x => x.ClassOffering!.SubjectId == offering.SubjectId))
            throw new InvalidOperationException("This enrollment already includes the subject in another section.");
        if (offering.ReservedSeats >= offering.Capacity) throw new InvalidOperationException("This class has no available seats.");
        await EnsureWaitlistPriorityAsync(enrollment.Id, offering.Id, cancellationToken);
        enrollment.Items.Add(new EnrollmentItem { ClassOfferingId = offering.Id, ClassOffering = offering, Units = offering.Subject!.Units });
        enrollment.TotalUnits += offering.Subject.Units;
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    public async Task<EnrollmentResponse> RemoveItemAsync(ClaimsPrincipal user, Guid publicId, Guid itemPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await EnsureSelfEnrollmentEnabledAsync(user, institutionId, cancellationToken);
        var enrollment = await AccessibleEnrollments(user, institutionId).Include(x => x.Student).Include(x => x.AcademicTerm).Include(x => x.Items).ThenInclude(x => x.ClassOffering).SingleOrDefaultAsync(x => x.PublicId == publicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment draft was not found.");
        if (enrollment.Status != "Draft" || (user.IsInRole("student") && enrollment.AcademicTerm?.IsCurrent != true))
            throw new InvalidOperationException("This enrollment cannot be changed.");
        var item = enrollment.Items.SingleOrDefault(x => x.PublicId == itemPublicId)
            ?? throw new KeyNotFoundException("Enrollment item was not found.");
        enrollment.Items.Remove(item);
        enrollment.TotalUnits -= item.Units;
        db.EnrollmentItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    public async Task<TuitionEstimateResponse?> PreviewAssessmentAsync(ClaimsPrincipal user, Guid publicId, QuoteEnrollmentRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var enrollment = await AccessibleEnrollments(user, institutionId).AsNoTracking()
            .Where(item => item.PublicId == publicId)
            .Select(item => new { item.AcademicTermId, item.Student!.CampusId, item.Student.ProgramId })
            .SingleOrDefaultAsync(cancellationToken) ?? throw new KeyNotFoundException("The enrollment was not found.");
        if (request.OfferingPublicIds.Length == 0) return null;
        var offerings = await db.ClassOfferings.AsNoTracking().Where(item => request.OfferingPublicIds.Contains(item.PublicId)
                && item.AcademicTermId == enrollment.AcademicTermId && (item.CampusId == null || item.CampusId == enrollment.CampusId))
            .Select(item => new { item.SubjectId, item.Subject!.Units }).ToListAsync(cancellationToken);
        if (offerings.Count != request.OfferingPublicIds.Length || offerings.Select(item => item.SubjectId).Distinct().Count() != offerings.Count)
            throw new InvalidOperationException("Select distinct subjects offered within the student’s campus and term.");
        var units = offerings.Sum(item => item.Units);
        return await QuoteAsync(enrollment.AcademicTermId, enrollment.ProgramId, units, cancellationToken);
    }

    private async Task<TuitionEstimateResponse?> QuoteAsync(long termId, long programId, decimal units, CancellationToken cancellationToken)
    {
        var schedule = await tuitionSchedules.FindAsync(termId, programId, cancellationToken);
        if (schedule is null) return null;
        var total = schedule.Calculate(units);
        return new(units, total - schedule.MiscellaneousFee, schedule.MiscellaneousFee, total);
    }

    public async Task<EnrollmentValidationResponse> ValidateAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var enrollment = await LoadEnrollmentAsync(user, publicId, institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment was not found.");
        if (enrollment.Status is not ("Draft" or "Approved"))
            return new(enrollment.PublicId, false, enrollment.TotalUnits, [new("status", "Only draft or approved enrollments can be validated.")]);
        return await ToValidationResponseAsync(enrollment, cancellationToken);
    }

    public async Task<EnrollmentResponse> SubmitAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await EnsureSelfEnrollmentEnabledAsync(user, institutionId, cancellationToken);
        var enrollment = await LoadEnrollmentAsync(user, publicId, institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment draft was not found.");
        if (enrollment.Status == "Submitted") return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
        if (enrollment.Status != "Draft" || (user.IsInRole("student") && enrollment.AcademicTerm?.IsCurrent != true))
            throw new InvalidOperationException("This enrollment cannot be submitted.");
        var validation = await ToValidationResponseAsync(enrollment, cancellationToken);
        if (!validation.IsValid) throw new InvalidOperationException(string.Join(" ", validation.Issues.Select(issue => issue.Message)));
        enrollment.Status = "Submitted";
        await notifications.QueueForStudentAsync(enrollment.StudentId, $"enrollment:{enrollment.PublicId}:Submitted", "Enrollment submitted", "Your enrollment was submitted for review.", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    public async Task<EnrollmentResponse> ApproveAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        EnsureRegistrarOrAdministrator(user);
        var institutionId = RequireInstitutionId(user);
        var enrollment = await LoadEnrollmentAsync(user, publicId, institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment was not found.");
        if (enrollment.Status == "Approved") return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
        if (enrollment.Status != "Submitted") throw new InvalidOperationException("Only submitted enrollments can be approved.");
        enrollment.Status = "Approved";
        enrollment.ApprovedByPublicId = InstitutionAccess.RequireAccountPublicId(user);
        await notifications.QueueForStudentAsync(enrollment.StudentId, $"enrollment:{enrollment.PublicId}:Approved", "Enrollment approved", "A registrar approved your enrollment.", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    public async Task<EnrollmentResponse> ConfirmAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var enrollment = await LoadEnrollmentAsync(user, publicId, institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment was not found.");
        if (enrollment.Status == "Confirmed") return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
        if (enrollment.Status != "Approved") throw new InvalidOperationException("Only approved enrollments can be confirmed.");
        if (enrollment.ApprovedByPublicId == InstitutionAccess.RequireAccountPublicId(user)
            && await db.Institutions.AnyAsync(item => item.Id == institutionId && item.RequireIndependentEnrollmentConfirmation, cancellationToken))
            throw new InvalidOperationException("A different staff member must confirm this enrollment.");
        var validation = await ToValidationResponseAsync(enrollment, cancellationToken);
        if (!validation.IsValid) throw new InvalidOperationException(string.Join(" ", validation.Issues.Select(issue => issue.Message)));
        foreach (var item in enrollment.Items)
        {
            var offering = item.ClassOffering ?? throw new InvalidOperationException("Class offering is unavailable.");
            if (offering.ReservedSeats >= offering.Capacity) throw new InvalidOperationException($"Class {offering.SectionCode} has no available seats.");
            await EnsureWaitlistPriorityAsync(enrollment.Id, offering.Id, cancellationToken);
            offering.ReservedSeats++;
            offering.RowVersion = Guid.NewGuid().ToByteArray();
        }
        enrollment.Status = "Confirmed";
        await notifications.QueueForStudentAsync(enrollment.StudentId, $"enrollment:{enrollment.PublicId}:Confirmed", "Enrollment confirmed", "Your registration certificate is available in the student portal.", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    public async Task<IReadOnlyList<EnrollmentWaitlistResponse>> WaitlistAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var enrollment = await AccessibleEnrollments(user, institutionId).SingleOrDefaultAsync(item => item.PublicId == publicId, cancellationToken)
            ?? throw new KeyNotFoundException("The enrollment was not found.");
        var entries = await db.EnrollmentWaitlist.Where(item => item.EnrollmentId == enrollment.Id)
            .OrderBy(item => item.Id).Select(item => new { item.Id, item.ClassOfferingId, item.ClassOffering!.PublicId, item.ClassOffering.SectionCode })
            .ToListAsync(cancellationToken);
        var result = new List<EnrollmentWaitlistResponse>();
        foreach (var entry in entries)
        {
            var position = await db.EnrollmentWaitlist.IgnoreQueryFilters().CountAsync(item =>
                item.ClassOfferingId == entry.ClassOfferingId && item.Id < entry.Id && (item.Enrollment!.Status == "Draft" || item.Enrollment.Status == "Submitted" || item.Enrollment.Status == "Approved"), cancellationToken);
            result.Add(new(entry.PublicId, position + 1, entry.SectionCode));
        }
        return result;
    }

    public async Task<IReadOnlyList<EnrollmentWaitlistResponse>> SetWaitlistAsync(ClaimsPrincipal user, Guid publicId, Guid offeringPublicId, bool join, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await EnsureSelfEnrollmentEnabledAsync(user, institutionId, cancellationToken);
        var enrollment = await LoadEnrollmentAsync(user, publicId, institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The enrollment was not found.");
        if (enrollment.Status != "Draft" || enrollment.AcademicTerm?.IsCurrent != true)
            throw new InvalidOperationException("Waitlists are available only for current-term drafts.");
        var offering = await db.ClassOfferings.SingleOrDefaultAsync(item => item.PublicId == offeringPublicId
            && item.AcademicTermId == enrollment.AcademicTermId && (item.CampusId == null || item.CampusId == enrollment.Student!.CampusId), cancellationToken)
            ?? throw new KeyNotFoundException("The offering was not found in the student’s campus and term.");
        var entry = await db.EnrollmentWaitlist.SingleOrDefaultAsync(item => item.EnrollmentId == enrollment.Id && item.ClassOfferingId == offering.Id, cancellationToken);
        if (join && entry is null)
        {
            if (enrollment.Items.Any(item => item.ClassOffering!.SubjectId == offering.SubjectId))
                throw new InvalidOperationException("The draft already includes this subject.");
            var hasQueue = await db.EnrollmentWaitlist.IgnoreQueryFilters().AnyAsync(item => item.ClassOfferingId == offering.Id
                && (item.Enrollment!.Status == "Draft" || item.Enrollment.Status == "Submitted" || item.Enrollment.Status == "Approved"), cancellationToken);
            if (offering.ReservedSeats < offering.Capacity && !hasQueue)
                throw new InvalidOperationException("This offering has a seat available. Add it to the enrollment.");
            db.EnrollmentWaitlist.Add(new EnrollmentWaitlistEntry { EnrollmentId = enrollment.Id, ClassOfferingId = offering.Id });
        }
        if (!join && entry is not null) db.EnrollmentWaitlist.Remove(entry);
        await db.SaveChangesAsync(cancellationToken);
        return await WaitlistAsync(user, publicId, cancellationToken);
    }

    public async Task<IReadOnlyList<EnrollmentAmendmentResponse>> AmendmentsAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var enrollment = await AccessibleEnrollments(user, institutionId).Where(item => item.PublicId == publicId).Select(item => (long?)item.Id)
            .SingleOrDefaultAsync(cancellationToken) ?? throw new KeyNotFoundException("The enrollment was not found.");
        return await db.EnrollmentAmendments.AsNoTracking().Where(item => item.EnrollmentId == enrollment)
            .OrderByDescending(item => item.CreatedAtUtc).Take(50)
            .Select(item => new EnrollmentAmendmentResponse(item.PublicId, item.Reason, item.PreviousUnits, item.CurrentUnits, item.PreviousAssessment, item.CurrentAssessment, item.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<EnrollmentResponse> AmendAsync(ClaimsPrincipal user, Guid publicId, AmendEnrollmentRequest request, CancellationToken cancellationToken)
    {
        EnsureRegistrarOrAdministrator(user);
        var institutionId = RequireInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var enrollment = await LoadEnrollmentAsync(user, publicId, institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The enrollment was not found.");
        if (enrollment.Status != "Confirmed" || enrollment.AcademicTerm?.IsCurrent != true)
            throw new InvalidOperationException("Only confirmed enrollments in the current term can be amended.");
        var previous = enrollment.Items.Select(item => item.ClassOffering!.PublicId).Order().ToArray();
        var requested = request.OfferingPublicIds.Order().ToArray();
        if (previous.SequenceEqual(requested)) return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
        var offerings = await db.ClassOfferings.Where(item => requested.Contains(item.PublicId) && item.AcademicTermId == enrollment.AcademicTermId
                && (item.CampusId == null || item.CampusId == enrollment.Student!.CampusId))
            .Include(item => item.Subject).ThenInclude(item => item!.Prerequisites).ThenInclude(item => item.PrerequisiteSubject)
            .ToListAsync(cancellationToken);
        if (offerings.Count != requested.Length) throw new KeyNotFoundException("One or more offerings are outside the student’s campus or term.");

        var previousUnits = enrollment.TotalUnits;
        var retained = enrollment.Items.Where(item => requested.Contains(item.ClassOffering!.PublicId)).Select(item => item.ClassOfferingId).ToHashSet();
        var removed = enrollment.Items.Where(item => !retained.Contains(item.ClassOfferingId)).ToList();
        var removedIds = removed.Select(item => item.Id).ToArray();
        if (await db.GradeRecords.AnyAsync(item => removedIds.Contains(item.EnrollmentItemId), cancellationToken))
            throw new InvalidOperationException("A class with a grade record cannot be removed through an enrollment amendment.");
        foreach (var item in removed)
        {
            if (item.ClassOffering!.ReservedSeats <= 0) throw new InvalidOperationException("A seat reservation needs reconciliation.");
            item.ClassOffering.ReservedSeats--;
            item.ClassOffering.RowVersion = Guid.NewGuid().ToByteArray();
            enrollment.Items.Remove(item);
            db.EnrollmentItems.Remove(item);
        }

        foreach (var offering in offerings.Where(item => !retained.Contains(item.Id)))
        {
            await EnsureWaitlistPriorityAsync(enrollment.Id, offering.Id, cancellationToken);
            enrollment.Items.Add(new EnrollmentItem { ClassOffering = offering, Units = offering.Subject!.Units });
        }

        enrollment.TotalUnits = enrollment.Items.Sum(item => item.Units);
        var validation = await ToValidationResponseAsync(enrollment, cancellationToken, retained);
        if (!validation.IsValid) throw new InvalidOperationException(string.Join(" ", validation.Issues.Select(item => item.Message)));
        foreach (var offering in offerings.Where(item => !retained.Contains(item.Id)))
        {
            offering.ReservedSeats++;
            offering.RowVersion = Guid.NewGuid().ToByteArray();
        }

        var assessment = await db.Assessments.SingleOrDefaultAsync(item => item.StudentId == enrollment.StudentId
            && item.AcademicTermId == enrollment.AcademicTermId, cancellationToken);
        var oldAssessment = assessment?.TotalAmount;
        if (assessment is not null)
        {
            var rate = assessment.TuitionPerUnit ?? throw new InvalidOperationException("The prior fee assessment needs reconciliation before amendment.");
            var total = decimal.Round(enrollment.TotalUnits * rate + (assessment.FixedTuition ?? 0) + (assessment.MiscellaneousFee ?? 0), 2, MidpointRounding.AwayFromZero);
            var ledger = await db.LedgerEntries.Where(item => item.StudentId == enrollment.StudentId && item.AcademicTermId == enrollment.AcademicTermId)
                .SumAsync(item => item.Amount, cancellationToken);
            var balance = total + ledger;
            if (total != assessment.TotalAmount && await db.AssessmentInstallments.AnyAsync(item => item.AssessmentId == assessment.Id, cancellationToken))
                throw new InvalidOperationException("Reconcile the assessment’s installment agreement before changing its total.");
            if (balance < 0) throw new InvalidOperationException("Record the required refund or credit adjustment before reducing the assessment.");
            assessment.AssessedUnits = enrollment.TotalUnits;
            assessment.TotalAmount = total;
            assessment.Status = balance == 0 ? "Paid" : balance == total ? "Open" : "Partially paid";
        }
        Guid.TryParse(user.FindFirstValue("sub"), out var actor);
        db.EnrollmentAmendments.Add(new EnrollmentAmendment
        {
            EnrollmentId = enrollment.Id,
            ActorPublicId = actor,
            Reason = request.Reason.Trim(),
            PreviousOfferings = previous,
            CurrentOfferings = requested,
            PreviousUnits = previousUnits,
            CurrentUnits = enrollment.TotalUnits,
            PreviousAssessment = oldAssessment,
            CurrentAssessment = assessment?.TotalAmount,
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    private async Task EnsureWaitlistPriorityAsync(long enrollmentId, long offeringId, CancellationToken cancellationToken)
    {
        var first = await db.EnrollmentWaitlist.IgnoreQueryFilters().Where(item => item.ClassOfferingId == offeringId && (item.Enrollment!.Status == "Draft" || item.Enrollment.Status == "Submitted" || item.Enrollment.Status == "Approved"))
            .OrderBy(item => item.Id).Select(item => (long?)item.EnrollmentId).FirstOrDefaultAsync(cancellationToken);
        if (first != null && first != enrollmentId)
            throw new InvalidOperationException("The next available seat is reserved for the first waitlisted enrollment.");
    }

    public async Task<EnrollmentResponse> CancelAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        EnsureRegistrarOrAdministrator(user);
        var institutionId = RequireInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        var enrollment = await LoadEnrollmentAsync(user, publicId, institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment was not found.");

        if (enrollment.Status == "Cancelled") return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
        if (enrollment.Status == "Confirmed")
        {
            if (await db.Assessments.AnyAsync(item => item.StudentId == enrollment.StudentId && item.AcademicTermId == enrollment.AcademicTermId, cancellationToken)
                || await db.GradeRecords.AnyAsync(item => item.EnrollmentItem!.EnrollmentId == enrollment.Id, cancellationToken))
                throw new InvalidOperationException("An enrollment with a posted assessment or grades requires a formal amendment.");
            foreach (var item in enrollment.Items)
            {
                var offering = item.ClassOffering!;
                if (offering.ReservedSeats <= 0) throw new InvalidOperationException("The reserved seat count needs reconciliation.");
                offering.ReservedSeats--;
                offering.RowVersion = Guid.NewGuid().ToByteArray();
            }
        }

        enrollment.Status = "Cancelled";
        await notifications.QueueForStudentAsync(enrollment.StudentId, $"enrollment:{enrollment.PublicId}:Cancelled", "Enrollment cancelled", "Your enrollment was cancelled. Contact the registrar if you need assistance.", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(user, enrollment, enrollment.Student!, enrollment.AcademicTerm!);
    }

    private IQueryable<Student> AccessibleStudents(ClaimsPrincipal user, long institutionId)
    {
        var students = db.Students.Where(student => student.Program!.InstitutionId == institutionId);
        if (!user.IsInRole("student")) return students;
        var email = user.FindFirstValue(ClaimTypes.Email);
        return students.Where(student => email != null && student.Email.ToLower() == email);
    }

    private IQueryable<Enrollment> AccessibleEnrollments(ClaimsPrincipal user, long institutionId)
    {
        var students = AccessibleStudents(user, institutionId);
        return db.Enrollments.Where(enrollment => enrollment.AcademicTerm!.InstitutionId == institutionId
            && students.Any(student => student.Id == enrollment.StudentId));
    }

    private async Task EnsureSelfEnrollmentEnabledAsync(ClaimsPrincipal user, long institutionId, CancellationToken cancellationToken)
    {
        if (user.IsInRole("student") && !await db.Institutions.AnyAsync(item => item.Id == institutionId && item.AllowSelfEnrollment, cancellationToken))
            throw new InvalidOperationException("Self-enrollment is closed.");
    }

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");

    private async Task<Enrollment?> LoadEnrollmentAsync(ClaimsPrincipal user, Guid publicId, long institutionId, CancellationToken cancellationToken) =>
        await AccessibleEnrollments(user, institutionId)
            .Include(x => x.Student)
            .Include(x => x.AcademicTerm)
            .Include(x => x.Items)
                .ThenInclude(x => x.ClassOffering)
                    .ThenInclude(x => x!.Subject)
                        .ThenInclude(x => x!.Prerequisites)
                            .ThenInclude(x => x.PrerequisiteSubject)
            .SingleOrDefaultAsync(x => x.PublicId == publicId && x.AcademicTerm!.InstitutionId == institutionId, cancellationToken);

    private async Task<EnrollmentValidationResponse> ToValidationResponseAsync(Enrollment enrollment, CancellationToken cancellationToken, HashSet<long>? retainedOfferingIds = null)
    {
        var issues = new List<EnrollmentValidationIssue>();
        if (enrollment.Items.Count == 0)
            issues.Add(new("empty", "At least one class offering is required before confirmation."));

        if (enrollment.Student?.Status != "Active")
            issues.Add(new("student_status", "Only active students can enroll."));

        var institution = await db.Institutions.AsNoTracking().SingleAsync(item => item.Id == enrollment.AcademicTerm!.InstitutionId, cancellationToken);
        if (enrollment.TotalUnits > institution.MaximumEnrollmentUnits)
            issues.Add(new("maximum_units", $"Enrollment exceeds the {institution.MaximumEnrollmentUnits:N2} unit limit."));
        var offerings = enrollment.Items.Select(item => item.ClassOffering).OfType<Features.Academic.Entities.ClassOffering>().ToArray();
        if (offerings.Length != enrollment.Items.Count)
            issues.Add(new("offering_missing", "One selected class offering is no longer available."));
        if (offerings.Select(offering => offering.SubjectId).Distinct().Count() != offerings.Length)
            issues.Add(new("duplicate_subject", "A subject can only be taken in one section."));

        var prerequisiteIds = offerings.SelectMany(offering => offering.Subject!.Prerequisites)
            .Select(prerequisite => prerequisite.PrerequisiteSubjectId).Distinct().ToArray();
        var passedSubjectIds = prerequisiteIds.Length == 0
            ? []
            : await db.GradeRecords
                .Where(record => record.StudentId == enrollment.StudentId
                    && record.Status == "Published"
                    && (institution.LowerGradesAreBetter ? record.Grade <= institution.PassingGrade : record.Grade >= institution.PassingGrade)
                    && prerequisiteIds.Contains(record.ClassOffering!.SubjectId))
                .Select(record => record.ClassOffering!.SubjectId)
                .Distinct()
                .ToListAsync(cancellationToken);

        if (prerequisiteIds.Length > 0)
        {
            var credited = await db.StudentSubjectCredits.Where(item => item.StudentId == enrollment.StudentId && prerequisiteIds.Contains(item.SubjectId))
                .Select(item => item.SubjectId).ToListAsync(cancellationToken);
            passedSubjectIds.AddRange(credited);
        }

        var selectedSubjectIds = offerings.Select(item => item.SubjectId).ToHashSet();
        foreach (var offering in offerings)
        {
            if (retainedOfferingIds?.Contains(offering.Id) != true && offering.ReservedSeats >= offering.Capacity)
                issues.Add(new("capacity", $"Class {offering.SectionCode} has no available seats."));

            foreach (var prerequisite in offering.Subject!.Prerequisites)
            {
                if (passedSubjectIds.Contains(prerequisite.PrerequisiteSubjectId)) continue;
                var code = prerequisite.PrerequisiteSubject?.Code ?? "the required subject";
                if (prerequisite.IsCorequisite)
                {
                    if (!selectedSubjectIds.Contains(prerequisite.PrerequisiteSubjectId))
                        issues.Add(new("corequisite", $"{offering.Subject.Code} must be taken with {code}."));
                }
                else
                {
                    issues.Add(new("prerequisite", $"{offering.Subject.Code} requires a published passing grade in {code}."));
                }
            }
        }

        for (var index = 0; index < offerings.Length; index++)
        {
            var left = offerings[index];
            if (left?.StartTime is null || left.EndTime is null) continue;
            for (var nextIndex = index + 1; nextIndex < offerings.Length; nextIndex++)
            {
                var right = offerings[nextIndex];
                if (right?.StartTime is null || right.EndTime is null || !HasCommonMeetingDay(left.MeetingDays, right.MeetingDays)) continue;
                if (left.StartTime < right.EndTime && right.StartTime < left.EndTime)
                    issues.Add(new("schedule_conflict", $"Classes {left.SectionCode} and {right.SectionCode} overlap on the selected schedule."));
            }
        }

        return new(enrollment.PublicId, issues.Count == 0, enrollment.TotalUnits, issues,
            await QuoteAsync(enrollment.AcademicTermId, enrollment.Student!.ProgramId, enrollment.TotalUnits, cancellationToken));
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

    private static EnrollmentResponse ToResponse(ClaimsPrincipal user, Enrollment enrollment, Features.Students.Entities.Student student, Features.Institution.Entities.AcademicTerm term) => new(
        enrollment.PublicId,
        enrollment.Status,
        student.FirstName + " " + student.LastName,
        student.StudentNumber,
        term.Label,
        enrollment.TotalUnits,
        enrollment.Items.Select(item => new EnrollmentItemResponse(item.PublicId, item.ClassOffering?.PublicId ?? Guid.Empty, item.ClassOffering?.SectionCode, item.Units, item.ClassOffering?.Subject?.Code)).ToArray(),
        enrollment.ApprovedByPublicId == InstitutionAccess.RequireAccountPublicId(user));
}
