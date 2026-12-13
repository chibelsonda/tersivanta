using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Admissions.Entities;
using Tersivanta.Api.Features.Admissions.Requests;
using Tersivanta.Api.Features.Admissions.Responses;

namespace Tersivanta.Api.Features.Admissions.Services;

public sealed class AdmissionConfigurationService(AppDbContext db)
{
    public async Task<AdmissionSettingsResponse> GetAsync(ClaimsPrincipal user, Guid? termPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var terms = await db.AcademicTerms.AsNoTracking().Where(term => term.InstitutionId == institutionId)
            .OrderByDescending(term => term.IsCurrent).ThenByDescending(term => term.Code)
            .Select(term => new { term.Id, term.PublicId, term.Label, term.IsCurrent }).ToListAsync(cancellationToken);
        var current = terms.FirstOrDefault(term => term.IsCurrent);
        var selectedTerm = termPublicId is null ? current : terms.Find(term => term.PublicId == termPublicId)
            ?? throw new KeyNotFoundException("The academic term was not found.");
        var choices = terms.Select(term => new AdmissionChoiceResponse(term.PublicId, term.Label)).ToArray();

        var requirements = await db.AdmissionRequirements.AsNoTracking().Where(item => item.InstitutionId == institutionId)
            .OrderByDescending(item => item.IsActive).ThenBy(item => item.Code)
            .Select(item => new AdmissionRequirementSettingsResponse(item.PublicId, item.Code, item.Name, item.IsRequired, item.IsActive, item.ApplicantType))
            .ToListAsync(cancellationToken);
        var campuses = await db.Campuses.AsNoTracking().Where(campus => campus.InstitutionId == institutionId)
            .OrderBy(campus => campus.Name).Select(campus => new AdmissionChoiceResponse(campus.PublicId, campus.Name))
            .ToListAsync(cancellationToken);
        var programs = await db.Programs.AsNoTracking().Where(program => program.InstitutionId == institutionId)
            .OrderBy(program => program.Code).Select(program => new AdmissionChoiceResponse(program.PublicId, program.Code + " · " + program.Name))
            .ToListAsync(cancellationToken);

        if (selectedTerm is null) return new(requirements, choices, campuses, programs, [], current?.PublicId);

        var admitted = ReservedSeats(institutionId);
        var quotas = await db.AdmissionQuotas.AsNoTracking()
            .Where(quota => quota.AcademicTermId == selectedTerm.Id && quota.Campus!.InstitutionId == institutionId && quota.Program!.InstitutionId == institutionId)
            .OrderBy(quota => quota.Campus!.Name).ThenBy(quota => quota.Program!.Code)
            .Select(quota => new AdmissionQuotaResponse(selectedTerm.PublicId, quota.Campus!.PublicId, quota.Program!.PublicId, quota.SeatLimit,
                admitted.Count(application => application.AcademicTermId == quota.AcademicTermId && application.CampusId == quota.CampusId && application.ProgramId == quota.ProgramId)))
            .ToListAsync(cancellationToken);
        return new(requirements, choices, campuses, programs, quotas, current?.PublicId);
    }

    public async Task<AdmissionRequirementSettingsResponse> SaveRequirementAsync(ClaimsPrincipal user, SaveAdmissionRequirementRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var code = request.Code.ToUpperInvariant();
        var requirement = request.PublicId is Guid id
            ? await db.AdmissionRequirements.SingleOrDefaultAsync(item => item.PublicId == id && item.InstitutionId == institutionId, cancellationToken)
                ?? throw new KeyNotFoundException("The admission requirement was not found.")
            : new AdmissionRequirement { InstitutionId = institutionId, Code = code, Name = request.Name.Trim() };
        if (requirement.Code != code)
            throw new InvalidOperationException("The code of an existing requirement cannot be changed. Retire it and add a new code.");
        if (requirement.Id == 0) db.AdmissionRequirements.Add(requirement);
        requirement.Name = request.Name.Trim();
        requirement.IsActive = request.IsActive;
        requirement.IsRequired = request.IsRequired;
        requirement.ApplicantType = request.ApplicantType;
        await db.SaveChangesAsync(cancellationToken);
        return new(requirement.PublicId, requirement.Code, requirement.Name, requirement.IsRequired, requirement.IsActive, requirement.ApplicantType);
    }

    public async Task<AdmissionQuotaResponse> SaveQuotaAsync(ClaimsPrincipal user, SetAdmissionQuotaRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var term = await db.AcademicTerms.SingleOrDefaultAsync(item => item.PublicId == request.TermPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The academic term was not found.");
        var campus = await db.Campuses.SingleOrDefaultAsync(item => item.PublicId == request.CampusPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The campus was not found.");
        var program = await db.Programs.SingleOrDefaultAsync(item => item.PublicId == request.ProgramPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The program was not found.");
        var accepted = await ReservedSeats(institutionId).CountAsync(item => item.AcademicTermId == term.Id
            && item.CampusId == campus.Id && item.ProgramId == program.Id, cancellationToken);
        if (request.SeatLimit is int limit && limit < accepted)
            throw new InvalidOperationException("The quota cannot be lower than the number of reserved seats.");

        var quota = await db.AdmissionQuotas.SingleOrDefaultAsync(item => item.AcademicTermId == term.Id && item.CampusId == campus.Id
            && item.ProgramId == program.Id, cancellationToken);
        if (quota is not null || request.SeatLimit is not null)
        {
            if (quota is null)
            {
                quota = new AdmissionQuota { AcademicTermId = term.Id, CampusId = campus.Id, ProgramId = program.Id };
                db.AdmissionQuotas.Add(quota);
            }
            quota.SeatLimit = request.SeatLimit;
            await db.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return new(term.PublicId, campus.PublicId, program.PublicId, request.SeatLimit, accepted);
    }

    public async Task EnsureSeatAvailableAsync(AdmissionApplication application, long institutionId, CancellationToken cancellationToken)
    {
        var limit = await db.AdmissionQuotas.Where(quota => quota.AcademicTermId == application.AcademicTermId
            && quota.CampusId == application.CampusId && quota.ProgramId == application.ProgramId)
            .Select(quota => quota.SeatLimit).SingleOrDefaultAsync(cancellationToken);
        if (limit is null) return;

        var reserved = await ReservedSeats(institutionId).CountAsync(item => item.AcademicTermId == application.AcademicTermId && item.CampusId == application.CampusId
            && item.ProgramId == application.ProgramId && item.Id != application.Id, cancellationToken);
        if (reserved >= limit)
            throw new InvalidOperationException("This program has reached its admission quota for the selected campus and term.");
    }

    private IQueryable<AdmissionApplication> ReservedSeats(long institutionId) =>
        db.AdmissionApplications.Where(item => item.Program!.InstitutionId == institutionId
            && (item.Status == "Accepted" || (item.Status == "ConditionallyAccepted" && item.ConvertedStudentId != null)));

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId : throw new UnauthorizedAccessException("The session has no institution scope.");
}
