using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Finance.Entities;
using Tersivanta.Api.Features.Finance.Requests;
using Tersivanta.Api.Features.Finance.Responses;

namespace Tersivanta.Api.Features.Finance.Services;

public sealed class TuitionScheduleService(AppDbContext db)
{
    public Task<TuitionFeeSchedule?> FindAsync(long termId, long programId, CancellationToken cancellationToken) =>
        db.TuitionFeeSchedules.AsNoTracking().Where(item => item.AcademicTermId == termId && (item.ProgramId == null || item.ProgramId == programId))
            .OrderByDescending(item => item.ProgramId.HasValue).FirstOrDefaultAsync(cancellationToken);

    public Task<List<TuitionProgramResponse>> ProgramsAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        return db.Programs.AsNoTracking().Where(item => item.InstitutionId == institutionId)
            .OrderBy(item => item.Code).Select(item => new TuitionProgramResponse(item.PublicId, item.Code + " · " + item.Name))
            .Take(200).ToListAsync(cancellationToken);
    }

    public Task<List<TuitionFeeScheduleResponse>> ListAsync(ClaimsPrincipal user, Guid termPublicId, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        return db.TuitionFeeSchedules.AsNoTracking().Where(item => item.AcademicTerm!.InstitutionId == institutionId
            && item.AcademicTerm.PublicId == termPublicId).OrderBy(item => item.Program!.Code)
            .Select(item => new TuitionFeeScheduleResponse(item.PublicId, item.Program == null ? null : item.Program.PublicId,
                item.Program == null ? null : item.Program.Code, item.TuitionPerUnit, item.FixedTuition, item.MiscellaneousFee))
            .ToListAsync(cancellationToken);
    }

    public async Task<TuitionFeeScheduleResponse> SetAsync(ClaimsPrincipal user, Guid termPublicId, SetTuitionFeeScheduleRequest request, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var term = await db.AcademicTerms.SingleOrDefaultAsync(item => item.PublicId == termPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The term was not found.");
        var program = request.ProgramPublicId is null ? null : await db.Programs
            .SingleOrDefaultAsync(item => item.PublicId == request.ProgramPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The program was not found.");
        var existing = await db.TuitionFeeSchedules.SingleOrDefaultAsync(item => item.AcademicTermId == term.Id
            && item.ProgramId == (program == null ? null : program.Id), cancellationToken);
        var schedule = existing ?? new TuitionFeeSchedule { AcademicTermId = term.Id, ProgramId = program?.Id };
        schedule.TuitionPerUnit = request.TuitionPerUnit;
        schedule.FixedTuition = request.FixedTuition;
        schedule.MiscellaneousFee = request.MiscellaneousFee;
        if (existing is null) db.TuitionFeeSchedules.Add(schedule);
        await db.SaveChangesAsync(cancellationToken);
        return new(schedule.PublicId, program?.PublicId, program?.Code, schedule.TuitionPerUnit, schedule.FixedTuition, schedule.MiscellaneousFee);
    }

    private static long GetInstitution(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId : throw new UnauthorizedAccessException("The session has no institution scope.");
}
