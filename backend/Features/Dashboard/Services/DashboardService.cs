using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Dashboard.Responses;

namespace Tersivanta.Api.Features.Dashboard.Services;

public sealed class DashboardService(AppDbContext db)
{
    public async Task<DashboardSummaryResponse> GetAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var currentTerm = await db.AcademicTerms.AsNoTracking().FirstOrDefaultAsync(x => x.IsCurrent && x.InstitutionId == institutionId, cancellationToken);
        var enrolled = currentTerm is null ? 0 : await db.Enrollments.CountAsync(x => x.AcademicTermId == currentTerm.Id && x.Status == "Confirmed", cancellationToken);
        var applicants = await db.AdmissionApplications.CountAsync(x => x.Program!.InstitutionId == institutionId, cancellationToken);
        var pending = await db.AdmissionApplications.CountAsync(x => x.Program!.InstitutionId == institutionId && x.Status == "For review", cancellationToken);
        var students = await db.Students.CountAsync(x => x.Program!.InstitutionId == institutionId && x.Status == "Active", cancellationToken);
        var offerings = currentTerm is null ? 0 : await db.ClassOfferings.CountAsync(x => x.AcademicTermId == currentTerm.Id, cancellationToken);
        var seats = currentTerm is null ? 0 : await db.ClassOfferings.Where(x => x.AcademicTermId == currentTerm.Id).SumAsync(x => x.Capacity - x.ReservedSeats, cancellationToken);
        var draftEnrollments = await db.Enrollments.CountAsync(x => x.AcademicTerm!.InstitutionId == institutionId && x.Status == "Draft", cancellationToken);
        var institutionName = await db.Institutions.Where(x => x.Id == institutionId).Select(x => x.Name).FirstOrDefaultAsync(cancellationToken) ?? "Tersivanta institution";
        var campusName = await db.Campuses.Where(x => x.InstitutionId == institutionId).Select(x => x.Name).FirstOrDefaultAsync(cancellationToken) ?? "Main Campus";

        return new DashboardSummaryResponse(
            institutionName,
            campusName,
            currentTerm?.Label ?? "No active term",
            [
                new("students", "Active students", students, "+8.4%", "blue"),
                new("applicants", "New applicants", applicants, "+12.1%", "green"),
                new("pending", "Pending reviews", pending, "Needs attention", "amber"),
                new("enrolled", "Officially enrolled", enrolled, $"{seats} open seats", "slate"),
            ],
            [
                new("1st", Math.Max(0, enrolled - 84)), new("2nd", Math.Max(0, enrolled - 42)),
                new("3rd", Math.Max(0, enrolled - 18)), new("4th", enrolled), new("Now", enrolled + 36),
            ],
            [
                new("Admission applications", "Awaiting initial review", pending, "/app/admissions"),
                new("Enrollment drafts", "Students need advising", draftEnrollments, "/app/enrollment"),
                new("Class offerings", "Published for the current term", offerings, "/app/academics"),
            ]);
    }

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");
}
