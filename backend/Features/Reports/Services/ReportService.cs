using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Reports.Responses;

namespace Tersivanta.Api.Features.Reports.Services;

public sealed class ReportService(AppDbContext db)
{
    public async Task<ReportsOverviewResponse> GetOverviewAsync(ClaimsPrincipal user, Guid? termPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var terms = await db.AcademicTerms.AsNoTracking()
            .Where(term => term.InstitutionId == institutionId)
            .OrderByDescending(term => term.IsCurrent)
            .ThenByDescending(term => term.Code)
            .Select(term => new ReportTermResponse(term.PublicId, term.Label, term.IsCurrent))
            .ToListAsync(cancellationToken);
        var selectedTerm = await db.AcademicTerms.AsNoTracking()
            .SingleOrDefaultAsync(term => term.InstitutionId == institutionId && (termPublicId == null ? term.IsCurrent : term.PublicId == termPublicId), cancellationToken)
            ?? throw new KeyNotFoundException("The selected academic term was not found in the authorized scope.");

        var activeStudents = await db.Students.CountAsync(student => student.Status == "Active" && student.Program!.InstitutionId == institutionId, cancellationToken);
        var confirmedEnrollments = await db.Enrollments.CountAsync(enrollment => enrollment.AcademicTermId == selectedTerm.Id && enrollment.Status == "Confirmed" && enrollment.Student!.Program!.InstitutionId == institutionId, cancellationToken);
        var enrollmentRows = await db.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.AcademicTermId == selectedTerm.Id && enrollment.Status == "Confirmed" && enrollment.Student!.Program!.InstitutionId == institutionId)
            .Select(enrollment => new { Program = enrollment.Student!.Program!.Code, enrollment.TotalUnits })
            .ToListAsync(cancellationToken);
        var admissionStatuses = await db.AdmissionApplications.AsNoTracking()
            .Where(application => application.Program!.InstitutionId == institutionId)
            .GroupBy(application => application.Status)
            .Select(group => new ReportStatusResponse(group.Key, group.Count()))
            .OrderByDescending(item => item.Count)
            .ToListAsync(cancellationToken);
        var assessed = await db.Assessments.AsNoTracking()
            .Where(assessment => assessment.AcademicTermId == selectedTerm.Id && assessment.Student!.Program!.InstitutionId == institutionId)
            .SumAsync(assessment => (decimal?)assessment.TotalAmount, cancellationToken) ?? 0;
        var paid = -(await db.LedgerEntries.AsNoTracking()
            .Where(entry => entry.AcademicTermId == selectedTerm.Id && entry.Student!.Program!.InstitutionId == institutionId)
            .SumAsync(entry => (decimal?)entry.Amount, cancellationToken) ?? 0);
        var totalGrades = await db.GradeRecords.CountAsync(record => record.ClassOffering!.AcademicTermId == selectedTerm.Id && record.Student!.Program!.InstitutionId == institutionId, cancellationToken);
        var publishedGrades = await db.GradeRecords.CountAsync(record => record.ClassOffering!.AcademicTermId == selectedTerm.Id && record.Student!.Program!.InstitutionId == institutionId && record.Status == "Published", cancellationToken);

        return new(
            new ReportTermResponse(selectedTerm.PublicId, selectedTerm.Label, selectedTerm.IsCurrent),
            terms,
            [
                new("active_students", "Active students", activeStudents, "count"),
                new("confirmed_enrollments", "Confirmed enrollments", confirmedEnrollments, "count"),
                new("assessed", "Assessed", decimal.Round(assessed, 2), "currency"),
                new("paid", "Paid", decimal.Round(paid, 2), "currency"),
                new("outstanding", "Outstanding", decimal.Round(Math.Max(0, assessed - paid), 2), "currency"),
            ],
            enrollmentRows
                .GroupBy(row => row.Program)
                .Select(group => new ReportBreakdownResponse(group.Key, group.Count(), group.Sum(row => row.TotalUnits)))
                .OrderByDescending(item => item.Count)
                .ToArray(),
            admissionStatuses,
            publishedGrades,
            totalGrades);
    }

    public async Task<byte[]> ExportEnrollmentCsvAsync(ClaimsPrincipal user, Guid? termPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var term = await db.AcademicTerms.AsNoTracking()
            .SingleOrDefaultAsync(item => item.InstitutionId == institutionId && (termPublicId == null ? item.IsCurrent : item.PublicId == termPublicId), cancellationToken)
            ?? throw new KeyNotFoundException("The selected academic term was not found in the authorized scope.");
        var rows = await db.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.AcademicTermId == term.Id && enrollment.Status == "Confirmed" && enrollment.Student!.Program!.InstitutionId == institutionId)
            .OrderBy(enrollment => enrollment.Student!.StudentNumber)
            .Select(enrollment => new
            {
                enrollment.Student!.StudentNumber,
                StudentName = enrollment.Student.FirstName + " " + enrollment.Student.LastName,
                Program = enrollment.Student.Program!.Code,
                enrollment.Status,
                enrollment.TotalUnits,
            })
            .ToListAsync(cancellationToken);
        var csv = new StringBuilder("Student number,Student name,Program,Status,Total units\n");
        foreach (var row in rows)
        {
            csv.AppendLine(string.Join(',',
                Escape(row.StudentNumber),
                Escape(row.StudentName),
                Escape(row.Program),
                Escape(row.Status),
                row.TotalUnits.ToString("0.##", CultureInfo.InvariantCulture)));
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    private static string Escape(string value) => $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");
}
