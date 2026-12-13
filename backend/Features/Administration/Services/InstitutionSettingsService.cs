using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Administration.Requests;
using Tersivanta.Api.Features.Administration.Responses;
using Tersivanta.Api.Features.Institution.Entities;

namespace Tersivanta.Api.Features.Administration.Services;

public sealed class InstitutionSettingsService(AppDbContext db)
{
    public async Task<InstitutionOrganizationResponse> OrganizationAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var campuses = await db.Campuses.AsNoTracking().Where(item => item.InstitutionId == institutionId)
            .Select(item => new OrganizationUnitResponse(item.PublicId, "campus", item.Code, item.Name, null)).ToListAsync(cancellationToken);
        var colleges = await db.Colleges.AsNoTracking().Where(item => item.InstitutionId == institutionId)
            .Select(item => new OrganizationUnitResponse(item.PublicId, "college", item.Code, item.Name, item.Campus == null ? null : item.Campus.PublicId)).ToListAsync(cancellationToken);
        var departments = await db.Departments.AsNoTracking().Where(item => item.InstitutionId == institutionId)
            .Select(item => new OrganizationUnitResponse(item.PublicId, "department", item.Code, item.Name, item.College == null ? null : item.College.PublicId)).ToListAsync(cancellationToken);
        var programs = await db.Programs.AsNoTracking().Where(item => item.InstitutionId == institutionId).OrderBy(item => item.Code)
            .Select(item => new ProgramDepartmentResponse(item.PublicId, item.Code + " · " + item.Name, item.Department == null ? null : item.Department.PublicId))
            .ToListAsync(cancellationToken);
        return new(campuses.Concat(colleges).Concat(departments).OrderBy(item => item.Name).ToArray(), programs);
    }

    public async Task<OrganizationUnitResponse> CreateAsync(ClaimsPrincipal user, CreateOrganizationUnitRequest request, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        EntityBase unit;
        switch (request.Type)
        {
            case "campus":
                if (request.ParentPublicId != null) throw new InvalidOperationException("A campus cannot have a parent unit.");
                var campus = new Campus { InstitutionId = institutionId, Code = code, Name = name };
                db.Campuses.Add(campus);
                unit = campus;
                break;
            case "college":
                var parentCampus = request.ParentPublicId is null ? null : await db.Campuses.SingleOrDefaultAsync(item =>
                    item.InstitutionId == institutionId && item.PublicId == request.ParentPublicId, cancellationToken)
                    ?? throw new KeyNotFoundException("The campus was not found.");
                var college = new College { InstitutionId = institutionId, Code = code, Name = name, CampusId = parentCampus?.Id };
                db.Colleges.Add(college);
                unit = college;
                break;
            default:
                var parentCollege = request.ParentPublicId is null ? null : await db.Colleges.SingleOrDefaultAsync(item =>
                    item.InstitutionId == institutionId && item.PublicId == request.ParentPublicId, cancellationToken)
                    ?? throw new KeyNotFoundException("The college was not found.");
                var department = new Department { InstitutionId = institutionId, Code = code, Name = name, CollegeId = parentCollege?.Id };
                db.Departments.Add(department);
                unit = department;
                break;
        }
        await db.SaveChangesAsync(cancellationToken);
        return new(unit.PublicId, request.Type, code, name, request.ParentPublicId);
    }

    public async Task<ProgramDepartmentResponse> AssignProgramAsync(ClaimsPrincipal user, Guid publicId, AssignProgramDepartmentRequest request, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var program = await db.Programs.SingleOrDefaultAsync(item => item.PublicId == publicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The program was not found.");
        var department = request.DepartmentPublicId is null ? null : await db.Departments
            .SingleOrDefaultAsync(item => item.InstitutionId == institutionId && item.PublicId == request.DepartmentPublicId, cancellationToken)
            ?? throw new KeyNotFoundException("The department was not found.");
        program.DepartmentId = department?.Id;
        await db.SaveChangesAsync(cancellationToken);
        return new(program.PublicId, program.Code + " · " + program.Name, department?.PublicId);
    }

    public async Task<AcademicPolicyRequest> AcademicPolicyAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var item = await db.Institutions.AsNoTracking().SingleAsync(institution => institution.Id == institutionId, cancellationToken);
        return new(item.GradeMinimum, item.GradeMaximum, item.PassingGrade, item.LowerGradesAreBetter,
            item.MaximumEnrollmentUnits, item.RequiredNstpUnits, item.RequireGraduationClearance, item.HonorsGrade);
    }

    public async Task<AcademicPolicyRequest> UpdateAcademicPolicyAsync(ClaimsPrincipal user, AcademicPolicyRequest request, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var item = await db.Institutions.SingleAsync(institution => institution.Id == institutionId, cancellationToken);
        item.GradeMinimum = request.GradeMinimum;
        item.GradeMaximum = request.GradeMaximum;
        item.PassingGrade = request.PassingGrade;
        item.LowerGradesAreBetter = request.LowerGradesAreBetter;
        item.MaximumEnrollmentUnits = request.MaximumUnits;
        item.RequiredNstpUnits = request.RequiredNstpUnits;
        item.RequireGraduationClearance = request.RequireGraduationClearance;
        item.HonorsGrade = request.HonorsGrade;
        await db.SaveChangesAsync(cancellationToken);
        return request;
    }

    private static long GetInstitution(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var id)
        ? id : throw new UnauthorizedAccessException("The session has no institution scope.");
}
