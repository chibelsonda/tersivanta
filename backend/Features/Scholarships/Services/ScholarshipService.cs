using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Scholarships.Entities;
using Tersivanta.Api.Features.Scholarships.Requests;
using Tersivanta.Api.Features.Scholarships.Responses;
using Tersivanta.Api.Features.Finance.Entities;

namespace Tersivanta.Api.Features.Scholarships.Services;

public sealed class ScholarshipService(AppDbContext db)
{
    public async Task<ScholarshipOverviewResponse> GetOverviewAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var term = await db.AcademicTerms.AsNoTracking().Where(item => item.IsCurrent && item.InstitutionId == institutionId).Select(item => new ScholarshipTermResponse(item.PublicId, item.Label)).SingleOrDefaultAsync(cancellationToken);
        if (term is null)
        {
            return new(null, [], []);
        }

        var termId = await db.AcademicTerms.Where(item => item.IsCurrent && item.InstitutionId == institutionId).Select(item => item.Id).SingleAsync(cancellationToken);
        var programs = await db.ScholarshipPrograms.AsNoTracking().Where(item => item.InstitutionId == institutionId && item.IsActive).OrderBy(item => item.Name).Select(item => new ScholarshipProgramResponse(item.PublicId, item.Code, item.Name, item.BenefitDescription, item.MaxAward, item.AllowStacking)).ToListAsync(cancellationToken);
        var applications = await db.ScholarshipApplications.AsNoTracking()
            .Where(item => item.AcademicTermId == termId && item.ScholarshipProgram!.InstitutionId == institutionId)
            .OrderByDescending(item => item.AppliedAtUtc)
            .Select(item => new ScholarshipApplicationResponse(
                item.PublicId,
                item.Student!.FirstName + " " + item.Student.LastName,
                item.Student.StudentNumber,
                item.Student.Program!.Code,
                item.ScholarshipProgram!.Name,
                item.Status,
                item.Award!.Amount,
                item.Award == null ? 0 : item.Award.Allocations.Sum(allocation => allocation.Amount),
                item.Award == null ? 0 : item.Award.Amount - item.Award.Allocations.Sum(allocation => allocation.Amount),
                item.DecisionReason,
                item.AppliedAtUtc,
                db.Enrollments.Any(enrollment => enrollment.StudentId == item.StudentId && enrollment.AcademicTermId == termId && enrollment.Status == "Confirmed")))
            .ToListAsync(cancellationToken);
        return new(term, programs, applications);
    }

    public async Task<ScholarshipApplicationResponse> CreateApplicationAsync(ClaimsPrincipal user, CreateScholarshipApplicationRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var student = await db.Students.Include(item => item.Program).SingleOrDefaultAsync(item => item.PublicId == request.StudentPublicId && item.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The student was not found in the authorized scope.");
        var program = await db.ScholarshipPrograms.SingleOrDefaultAsync(item => item.PublicId == request.ScholarshipProgramPublicId && item.InstitutionId == institutionId && item.IsActive, cancellationToken)
            ?? throw new KeyNotFoundException("The scholarship program was not found in the authorized scope.");
        var term = await db.AcademicTerms.SingleOrDefaultAsync(item => item.PublicId == request.AcademicTermPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The academic term was not found in the authorized scope.");
        if (!await db.Enrollments.AnyAsync(item => item.StudentId == student.Id && item.AcademicTermId == term.Id && item.Status == "Confirmed", cancellationToken))
        {
            throw new InvalidOperationException("A confirmed enrollment is required before applying for a scholarship.");
        }

        var application = await db.ScholarshipApplications.Include(item => item.Student).ThenInclude(item => item!.Program).Include(item => item.ScholarshipProgram).SingleOrDefaultAsync(item => item.StudentId == student.Id && item.ScholarshipProgramId == program.Id && item.AcademicTermId == term.Id, cancellationToken);
        if (application is not null)
        {
            return ToResponse(application, true);
        }

        application = new ScholarshipApplication { StudentId = student.Id, ScholarshipProgramId = program.Id, AcademicTermId = term.Id, Notes = request.Notes?.Trim() ?? "" };
        db.ScholarshipApplications.Add(application);
        await db.SaveChangesAsync(cancellationToken);
        await db.Entry(application).Reference(item => item.Student).LoadAsync(cancellationToken);
        await db.Entry(application.Student!).Reference(item => item.Program).LoadAsync(cancellationToken);
        await db.Entry(application).Reference(item => item.ScholarshipProgram).LoadAsync(cancellationToken);
        return ToResponse(application, true);
    }

    public async Task<ScholarshipApplicationResponse> DecideAsync(ClaimsPrincipal user, Guid publicId, DecideScholarshipApplicationRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var application = await db.ScholarshipApplications
            .Include(item => item.Student).ThenInclude(item => item!.Program)
            .Include(item => item.ScholarshipProgram)
            .Include(item => item.Award).ThenInclude(item => item!.Allocations)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.ScholarshipProgram!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The scholarship application was not found in the authorized scope.");
        var decision = request.Decision.Trim();
        if (decision.Equals("Approved", StringComparison.OrdinalIgnoreCase))
        {
            var awardAmount = request.AwardAmount!.Value;
            if (awardAmount > application.ScholarshipProgram!.MaxAward)
            {
                throw new InvalidOperationException($"Award amount cannot exceed the program maximum of {application.ScholarshipProgram.MaxAward:N2}.");
            }

            if (!application.ScholarshipProgram.AllowStacking && await db.ScholarshipAwards.AnyAsync(award => award.StudentId == application.StudentId && award.AcademicTermId == application.AcademicTermId && award.Status == "Active" && award.ScholarshipApplicationId != application.Id, cancellationToken))
            {
                throw new InvalidOperationException("This student already has an active non-stacking scholarship for the academic term.");
            }

            if (application.Award is null)
            {
                application.Award = new ScholarshipAward { StudentId = application.StudentId, AcademicTermId = application.AcademicTermId, Amount = awardAmount };
            }
            else
            {
                application.Award.Amount = awardAmount;
                application.Award.Status = "Active";
            }
        }

        application.Status = decision;
        application.DecisionReason = request.Reason?.Trim();
        application.DecidedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(application, true);
    }

    public async Task<ScholarshipApplicationResponse> AllocateAsync(ClaimsPrincipal user, Guid publicId, CreateScholarshipAllocationRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var application = await db.ScholarshipApplications
            .Include(item => item.Student).ThenInclude(item => item!.Program)
            .Include(item => item.ScholarshipProgram)
            .Include(item => item.Award).ThenInclude(item => item!.Allocations)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.ScholarshipProgram!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The scholarship application was not found in the authorized scope.");
        if (!application.Status.Equals("Approved", StringComparison.OrdinalIgnoreCase) || application.Award is null)
        {
            throw new InvalidOperationException("Only an approved scholarship application can receive an allocation.");
        }

        var existing = application.Award.Allocations.SingleOrDefault(item => item.IdempotencyKey == request.IdempotencyKey.Trim());
        if (existing is not null)
        {
            return ToResponse(application, true);
        }

        var allocated = application.Award.Allocations.Sum(item => item.Amount);
        if (request.Amount > application.Award.Amount - allocated)
        {
            throw new InvalidOperationException($"Allocation exceeds the remaining award of {application.Award.Amount - allocated:N2}.");
        }

        var allocation = new ScholarshipAllocation
        {
            ScholarshipAwardId = application.Award.Id,
            StudentId = application.StudentId,
            AcademicTermId = application.AcademicTermId,
            Amount = decimal.Round(request.Amount, 2),
            AllocationType = request.AllocationType.Trim(),
            Reference = request.Reference.Trim(),
            IdempotencyKey = request.IdempotencyKey.Trim(),
        };
        application.Award.Allocations.Add(allocation);
        db.ScholarshipAllocations.Add(allocation);

        if (request.AllocationType.Equals("Tuition", StringComparison.OrdinalIgnoreCase))
        {
            var assessment = await db.Assessments.SingleOrDefaultAsync(item => item.StudentId == application.StudentId && item.AcademicTermId == application.AcademicTermId, cancellationToken)
                ?? throw new InvalidOperationException("Generate a finance assessment before allocating a tuition scholarship.");
            db.LedgerEntries.Add(new LedgerEntry
            {
                StudentId = application.StudentId,
                AcademicTermId = application.AcademicTermId,
                Amount = -allocation.Amount,
                EntryType = "Scholarship",
                Description = "Scholarship tuition allocation",
                Reference = allocation.Reference,
                IdempotencyKey = $"scholarship:{allocation.IdempotencyKey}",
            });
            var paid = -await db.LedgerEntries.Where(item => item.StudentId == application.StudentId && item.AcademicTermId == application.AcademicTermId).SumAsync(item => (decimal?)item.Amount, cancellationToken) ?? 0;
            assessment.Status = assessment.TotalAmount - paid - allocation.Amount <= 0 ? "Paid" : "Partially paid";
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(application, true);
    }

    private static ScholarshipApplicationResponse ToResponse(ScholarshipApplication item, bool hasConfirmedEnrollment) => new(
        item.PublicId,
        item.Student is null ? "" : item.Student.FirstName + " " + item.Student.LastName,
        item.Student?.StudentNumber ?? "",
        item.Student?.Program?.Code ?? "",
        item.ScholarshipProgram?.Name ?? "",
        item.Status,
        item.Award?.Amount,
        item.Award?.Allocations.Sum(allocation => allocation.Amount) ?? 0,
        item.Award is null ? 0 : item.Award.Amount - item.Award.Allocations.Sum(allocation => allocation.Amount),
        item.DecisionReason,
        item.AppliedAtUtc,
        hasConfirmedEnrollment);

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");
}
