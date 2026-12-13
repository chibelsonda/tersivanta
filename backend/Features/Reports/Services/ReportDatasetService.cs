using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Reports.Requests;
using Tersivanta.Api.Features.Reports.Responses;

namespace Tersivanta.Api.Features.Reports.Services;

public sealed class ReportDatasetService(AppDbContext db)
{
    public async Task<ReportFilterOptions> FiltersAsync(ClaimsPrincipal user, CancellationToken token)
    {
        var institution = GetInstitution(user);
        var campuses = await db.Campuses.AsNoTracking().Where(item => item.InstitutionId == institution).OrderBy(item => item.Name)
            .Select(item => new ReportFilterOption(item.PublicId, item.Name)).ToListAsync(token);
        var departments = await db.Departments.AsNoTracking().Where(item => item.InstitutionId == institution).OrderBy(item => item.Name)
            .Select(item => new ReportFilterOption(item.PublicId, item.Name)).ToListAsync(token);
        var programs = await db.Programs.AsNoTracking().Where(item => item.InstitutionId == institution).OrderBy(item => item.Code)
            .Select(item => new ReportFilterOption(item.PublicId, item.Code + " · " + item.Name)).ToListAsync(token);
        return new(campuses, departments, programs);
    }

    public async Task<ReportDatasetResponse> GetAsync(ClaimsPrincipal user, string kind, ReportDatasetQuery filter, bool export, CancellationToken token)
    {
        var institution = GetInstitution(user);
        if (filter.From > filter.To) throw new InvalidOperationException("The end date must be on or after the start date.");
        var from = filter.From?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-8);
        var until = filter.To is DateOnly last && last < DateOnly.MaxValue ? last.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-8) : (DateTime?)null;
        long? termId = filter.TermPublicId is Guid term
            ? await db.AcademicTerms.Where(item => item.InstitutionId == institution && item.PublicId == term).Select(item => (long?)item.Id).SingleOrDefaultAsync(token)
                ?? throw new KeyNotFoundException("The term was not found.")
            : await db.AcademicTerms.Where(item => item.InstitutionId == institution && item.IsCurrent).Select(item => (long?)item.Id).FirstOrDefaultAsync(token);

        var students = db.Students.AsNoTracking().Where(item => item.Program!.InstitutionId == institution
            && (filter.CampusPublicId == null || item.Campus!.PublicId == filter.CampusPublicId)
            && (filter.DepartmentPublicId == null || item.Program.Department!.PublicId == filter.DepartmentPublicId)
            && (filter.ProgramPublicId == null || item.Program.PublicId == filter.ProgramPublicId));
        var studentIds = students.Select(item => item.Id);
        switch (kind)
        {
            case "enrollment":
                return await ReadAsync(["Student number", "Student", "Campus", "Program", "Year level", "Status", "Units"],
                    db.Enrollments.AsNoTracking().Where(item => item.AcademicTermId == termId && studentIds.Contains(item.StudentId)
                        && (from == null || item.CreatedAtUtc >= from) && (until == null || item.CreatedAtUtc < until))
                        .OrderBy(item => item.Student!.StudentNumber).ThenBy(item => item.Id)
                        .Select(item => new
                        {
                            item.Student!.StudentNumber,
                            Name = item.Student.FirstName + " " + item.Student.LastName,
                            Campus = item.Student.Campus!.Name,
                            Program = item.Student.Program!.Code,
                            item.Student.YearLevel,
                            item.Status,
                            item.TotalUnits
                        }),
                    row => [row.StudentNumber, row.Name, row.Campus, row.Program, row.YearLevel, row.Status, Number(row.TotalUnits)], filter, export, token);
            case "students":
                return await ReadAsync(["Student number", "Student", "Campus", "Program", "Year level", "Status"],
                    students.Where(item => (from == null || item.CreatedAtUtc >= from) && (until == null || item.CreatedAtUtc < until))
                        .OrderBy(item => item.StudentNumber).ThenBy(item => item.Id)
                        .Select(item => new
                        {
                            item.StudentNumber,
                            Name = item.FirstName + " " + item.LastName,
                            Campus = item.Campus!.Name,
                            Program = item.Program!.Code,
                            item.YearLevel,
                            item.Status
                        }),
                    row => [row.StudentNumber, row.Name, row.Campus, row.Program, row.YearLevel, row.Status], filter, export, token);
            case "admissions":
                return await ReadAsync(["Application", "Campus", "Program", "Applicant type", "Submitted", "Status"],
                    db.AdmissionApplications.AsNoTracking().Where(item => item.Program!.InstitutionId == institution
                        && (termId == null || item.AcademicTermId == termId || (filter.TermPublicId == null && item.AcademicTermId == null))
                        && (filter.CampusPublicId == null || item.Campus!.PublicId == filter.CampusPublicId)
                        && (filter.DepartmentPublicId == null || item.Program.Department!.PublicId == filter.DepartmentPublicId)
                        && (filter.ProgramPublicId == null || item.Program.PublicId == filter.ProgramPublicId)
                        && (from == null || item.SubmittedAtUtc >= from) && (until == null || item.SubmittedAtUtc < until))
                        .OrderByDescending(item => item.SubmittedAtUtc).ThenBy(item => item.Id)
                        .Select(item => new { item.ApplicationNumber, Campus = item.Campus!.Name, Program = item.Program!.Code, item.Type, item.SubmittedAtUtc, item.Status }),
                    row => [row.ApplicationNumber, row.Campus, row.Program, row.Type, Date(row.SubmittedAtUtc), row.Status], filter, export, token);
            case "collections":
                return await ReadAsync(["Student number", "Posted", "Type", "Reference", "Amount"],
                    db.LedgerEntries.AsNoTracking().Where(item => item.AcademicTermId == termId && studentIds.Contains(item.StudentId)
                        && (item.EntryType == "Payment" || item.EntryType == "Refund" || item.EntryType == "Reversal")
                        && (from == null || item.PostedAtUtc >= from) && (until == null || item.PostedAtUtc < until))
                        .OrderByDescending(item => item.PostedAtUtc).ThenBy(item => item.Id)
                        .Select(item => new { item.Student!.StudentNumber, item.PostedAtUtc, item.EntryType, item.Reference, item.Amount }),
                    row => [row.StudentNumber, Date(row.PostedAtUtc), row.EntryType, row.Reference, Number(-row.Amount)], filter, export, token);
            case "grades":
                return await ReadAsync(["Student number", "Subject", "Status", "Grade", "Released"],
                    db.GradeRecords.AsNoTracking().Where(item => item.ClassOffering!.AcademicTermId == termId && studentIds.Contains(item.StudentId)
                        && item.Status == "Published" && (from == null || item.PublishedAtUtc >= from) && (until == null || item.PublishedAtUtc < until))
                        .OrderBy(item => item.Student!.StudentNumber).ThenBy(item => item.Id)
                        .Select(item => new { item.Student!.StudentNumber, item.ClassOffering!.Subject!.Code, item.Status, item.Grade, item.PublishedAtUtc }),
                    row => [row.StudentNumber, row.Code, row.Status, row.Grade is decimal value ? Number(value) : "", row.PublishedAtUtc is DateTime released ? Date(released) : ""],
                    filter, export, token);
            case "scholarships":
                return await ReadAsync(["Student number", "Scholarship", "Status", "Award"],
                    db.ScholarshipApplications.AsNoTracking().Where(item => item.AcademicTermId == termId && studentIds.Contains(item.StudentId)
                        && (from == null || item.CreatedAtUtc >= from) && (until == null || item.CreatedAtUtc < until))
                        .OrderBy(item => item.Student!.StudentNumber).ThenBy(item => item.Id)
                        .Select(item => new { item.Student!.StudentNumber, item.ScholarshipProgram!.Name, item.Status, Amount = item.Award == null ? 0 : item.Award.Amount }),
                    row => [row.StudentNumber, row.Name, row.Status, Number(row.Amount)], filter, export, token);
            case "nstp":
                return await ReadAsync(["Student number", "Component", "Status", "Units"],
                    db.NstpRecords.AsNoTracking().Where(item => item.AcademicTermId == termId && item.InstitutionId == institution && studentIds.Contains(item.StudentId)
                        && (from == null || item.CreatedAtUtc >= from) && (until == null || item.CreatedAtUtc < until))
                        .OrderBy(item => item.Student!.StudentNumber).ThenBy(item => item.Id)
                        .Select(item => new { item.Student!.StudentNumber, item.Component, item.Status, item.Units }),
                    row => [row.StudentNumber, row.Component, row.Status, Number(row.Units)], filter, export, token);
            case "clearances":
                return await ReadAsync(["Student number", "Office", "Status", "Requested"],
                    db.Clearances.AsNoTracking().Where(item => item.AcademicTermId == termId && item.InstitutionId == institution && studentIds.Contains(item.StudentId)
                        && (from == null || item.RequestedAtUtc >= from) && (until == null || item.RequestedAtUtc < until))
                        .OrderBy(item => item.Student!.StudentNumber).ThenBy(item => item.Id)
                        .Select(item => new { item.Student!.StudentNumber, item.Office, item.Status, item.RequestedAtUtc }),
                    row => [row.StudentNumber, row.Office, row.Status, Date(row.RequestedAtUtc)], filter, export, token);
            case "graduation":
                return await ReadAsync(["Student number", "Status", "Academic units", "NSTP units", "Evaluated"],
                    db.GraduationEvaluations.AsNoTracking().Where(item => item.InstitutionId == institution && studentIds.Contains(item.StudentId)
                        && (from == null || item.EvaluatedAtUtc >= from) && (until == null || item.EvaluatedAtUtc < until))
                        .OrderBy(item => item.Student!.StudentNumber).ThenBy(item => item.Id)
                        .Select(item => new { item.Student!.StudentNumber, item.Status, item.EarnedUnits, item.NstpUnits, item.EvaluatedAtUtc }),
                    row => [row.StudentNumber, row.Status, Number(row.EarnedUnits), Number(row.NstpUnits), Date(row.EvaluatedAtUtc)], filter, export, token);
            default:
                throw new KeyNotFoundException("The requested report was not found.");
        }
    }

    public static byte[] ExportCsv(ReportDatasetResponse report)
    {
        var csv = new StringBuilder();
        csv.AppendJoin(',', report.Columns.Select(Csv.Escape)).Append("\r\n");
        foreach (var row in report.Rows) csv.AppendJoin(',', row.Select(Csv.Escape)).Append("\r\n");
        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    private static async Task<ReportDatasetResponse> ReadAsync<T>(string[] columns, IQueryable<T> query, Func<T, string[]> row,
        ReportDatasetQuery filter, bool export, CancellationToken token)
    {
        const int exportMaximum = 10000;
        var count = await query.CountAsync(token);
        var size = export ? exportMaximum : Math.Clamp(filter.PageSize, 1, 100);
        var offset = export ? 0 : (Math.Max(filter.Page, 1) - 1L) * size;
        if (export && count > exportMaximum) throw new InvalidOperationException("Filter the report to 10,000 rows or fewer before exporting.");
        if (offset >= count) return new(columns, [], count);
        var items = await query.Skip((int)offset).Take(size).ToListAsync(token);
        return new(columns, items.Select(row).ToArray(), count);
    }

    private static string Number(decimal amount) => amount.ToString("0.##", CultureInfo.InvariantCulture);
    private static string Date(DateTime date) => date.AddHours(8).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static long GetInstitution(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institution)
        ? institution : throw new UnauthorizedAccessException("The session has no institution scope.");
}
