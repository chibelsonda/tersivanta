using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Students.Responses;

namespace Tersivanta.Api.Features.Students.Services;

public sealed class StudentService(AppDbContext db)
{
    public async Task<PagedResponse<StudentListItemResponse>> ListAsync(ClaimsPrincipal user, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Students
            .AsNoTracking()
            .Include(x => x.Program)
            .Include(x => x.Campus)
            .Where(x => x.Program!.InstitutionId == institutionId)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.StudentNumber.Contains(term) || x.FirstName.Contains(term) || x.LastName.Contains(term) || x.Email.Contains(term));
        }

        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new StudentListItemResponse(
                x.PublicId,
                x.StudentNumber,
                x.FirstName + " " + x.LastName,
                x.Program!.Code + " · " + x.Program.Name,
                x.YearLevel,
                x.Status,
                x.Campus!.Name,
                x.Email))
            .ToListAsync(cancellationToken);
        return new(items, total);
    }

    public Task<StudentResponse?> GetAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        return db.Students
            .AsNoTracking()
            .Include(x => x.Program)
            .Include(x => x.Campus)
            .Where(x => x.PublicId == publicId && x.Program!.InstitutionId == institutionId)
            .Select(x => new StudentResponse(
                x.PublicId,
                x.StudentNumber,
                x.FirstName + " " + x.LastName,
                x.Program!.Name,
                x.YearLevel,
                x.Status,
                x.Campus!.Name,
                x.Email,
                db.AdmissionApplications
                    .Where(application => application.ConvertedStudentId == x.Id)
                    .OrderByDescending(application => application.SubmittedAtUtc)
                    .Select(application => new StudentAdmissionHistoryResponse(
                        application.PublicId,
                        application.ApplicationNumber,
                        application.Program!.Code + " · " + application.Program.Name,
                        application.Status,
                        application.SubmittedAtUtc,
                        application.Decisions
                            .OrderByDescending(decision => decision.DecidedAtUtc)
                            .Select(decision => decision.Decision)
                            .FirstOrDefault()))
                    .ToList(),
                db.Enrollments
                    .Where(enrollment => enrollment.StudentId == x.Id)
                    .OrderByDescending(enrollment => enrollment.AcademicTerm!.CreatedAtUtc)
                    .Select(enrollment => new StudentEnrollmentHistoryResponse(
                        enrollment.PublicId,
                        enrollment.AcademicTerm!.Label,
                        enrollment.Status,
                        enrollment.TotalUnits,
                        enrollment.Items.Count))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);
    }

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");
}
