using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Students.Responses;
using Tersivanta.Api.Features.Students.Requests;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Students.Services;

public sealed class StudentService(AppDbContext db)
{
    public async Task<PagedResponse<StudentListItemResponse>> ListAsync(ClaimsPrincipal user, StudentDirectoryQuery filters, CancellationToken cancellationToken)
    {
        var query = FilterStudents(user, filters);
        var pageSize = Math.Clamp(filters.PageSize, 1, 100);
        var total = await query.LongCountAsync(cancellationToken);
        var offset = ((long)Math.Max(1, filters.Page) - 1) * pageSize;
        if (offset >= total || offset > int.MaxValue) return new([], total);

        var items = await Project(query.Skip((int)offset).Take(pageSize)).ToListAsync(cancellationToken);
        return new(items, total);
    }

    public async Task<StudentDirectoryOptions> GetOptionsAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var campuses = await db.Campuses.AsNoTracking().Where(campus => campus.InstitutionId == institutionId)
            .OrderBy(campus => campus.Name).Select(campus => new StudentDirectoryOption(campus.PublicId, campus.Name)).ToListAsync(cancellationToken);
        var programs = await db.Programs.AsNoTracking().Where(program => program.InstitutionId == institutionId)
            .OrderBy(program => program.Code).Select(program => new StudentDirectoryOption(program.PublicId, program.Code + " · " + program.Name)).ToListAsync(cancellationToken);
        var statuses = await db.Students.AsNoTracking().Where(student => student.Program!.InstitutionId == institutionId)
            .Select(student => student.Status).Distinct().OrderBy(status => status).ToListAsync(cancellationToken);
        return new(campuses, programs, statuses);
    }

    public async Task<Guid> CreateAsync(ClaimsPrincipal user, CreateStudentRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var campus = await db.Campuses.SingleOrDefaultAsync(item => item.PublicId == request.CampusPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The campus was not found in your scope.");
        var program = await db.Programs.SingleOrDefaultAsync(item => item.PublicId == request.ProgramPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The program was not found in your scope.");
        var student = new Student
        {
            CampusId = campus.Id,
            ProgramId = program.Id,
            CurriculumVersionId = await db.CurriculumVersions.Where(item => item.ProgramId == program.Id && item.IsCurrent)
                .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken),
            StudentNumber = request.StudentNumber.Trim(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            YearLevel = request.YearLevel.Trim(),
        };
        if (await db.Students.AnyAsync(item => item.Program!.InstitutionId == institutionId && item.Email == student.Email, cancellationToken))
            throw new InvalidOperationException("A student with this email already exists at the institution.");

        db.Students.Add(student);
        await db.SaveChangesAsync(cancellationToken);
        return student.PublicId;
    }

    public async Task<byte[]> ExportAsync(ClaimsPrincipal user, StudentDirectoryQuery filters, CancellationToken cancellationToken)
    {
        const int exportLimit = 10000;
        var items = await Project(FilterStudents(user, filters).Take(exportLimit + 1)).ToListAsync(cancellationToken);
        if (items.Count > exportLimit)
            throw new InvalidOperationException("Filter the directory to 10,000 records or fewer before exporting.");

        var csv = new StringBuilder("Student number,Student name,Program,Year level,Status,Campus,Email\r\n");
        foreach (var item in items)
            csv.AppendJoin(',', Csv.Escape(item.StudentNumber), Csv.Escape(item.Name), Csv.Escape(item.Program), Csv.Escape(item.YearLevel), Csv.Escape(item.Status), Csv.Escape(item.Campus), Csv.Escape(item.Email)).Append("\r\n");

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    private IOrderedQueryable<Student> FilterStudents(ClaimsPrincipal user, StudentDirectoryQuery filters)
    {
        var institutionId = RequireInstitutionId(user);
        var query = db.Students.AsNoTracking().Where(item => item.Program!.InstitutionId == institutionId);
        if (!string.IsNullOrWhiteSpace(filters.Search))
        {
            var term = filters.Search.Trim().ToLowerInvariant();
            query = query.Where(item => item.StudentNumber.ToLower().Contains(term) || (item.FirstName + " " + item.LastName).ToLower().Contains(term) || item.Email.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(filters.Status)) query = query.Where(item => item.Status == filters.Status);
        if (filters.CampusPublicId is Guid campus) query = query.Where(item => item.Campus!.PublicId == campus);
        if (filters.ProgramPublicId is Guid program) query = query.Where(item => item.Program!.PublicId == program);

        var ordered = filters.Sort switch
        {
            "name-desc" => query.OrderByDescending(item => item.LastName).ThenByDescending(item => item.FirstName),
            "number" => query.OrderBy(item => item.StudentNumber),
            "program" => query.OrderBy(item => item.Program!.Code).ThenBy(item => item.LastName),
            _ => query.OrderBy(item => item.LastName).ThenBy(item => item.FirstName),
        };
        return ordered.ThenBy(item => item.Id);
    }

    private static IQueryable<StudentListItemResponse> Project(IQueryable<Student> query) => query.Select(item =>
        new StudentListItemResponse(item.PublicId, item.StudentNumber, item.FirstName + " " + item.LastName,
            item.Program!.Code + " · " + item.Program.Name, item.YearLevel, item.Status, item.Campus!.Name, item.Email));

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
