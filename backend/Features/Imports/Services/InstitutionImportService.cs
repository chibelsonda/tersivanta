using System.Data;
using System.Globalization;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Faculty.Entities;
using Tersivanta.Api.Features.Finance.Entities;
using Tersivanta.Api.Features.Imports.Entities;
using Tersivanta.Api.Features.Imports.Responses;
using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Imports.Services;

public sealed class InstitutionImportService(AppDbContext db)
{
    public static IReadOnlyList<ImportTemplateResponse> Templates { get; } = [
        new("students", ["number", "firstName", "lastName", "email", "campus", "program", "yearLevel"]),
        new("faculty", ["number", "firstName", "lastName", "email", "department"]),
        new("campuses", ["code", "name"]),
        new("colleges", ["code", "name", "campus"]),
        new("departments", ["code", "name", "college"]),
        new("programs", ["code", "name", "degree", "requiredUnits", "department"]),
        new("subjects", ["code", "title", "units"]),
        new("offerings", ["term", "campus", "subject", "section", "capacity"]),
        new("curriculum", ["program", "version", "subject", "yearLevel", "semester", "required"]),
        new("tuition", ["term", "program", "tuitionPerUnit", "fixedTuition", "miscellaneousFee"]),
    ];

    public Task<List<ImportHistoryResponse>> HistoryAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        return db.ImportRuns.AsNoTracking().Where(item => item.InstitutionId == institutionId).OrderByDescending(item => item.CreatedAtUtc)
            .Take(100).Select(item => new ImportHistoryResponse(item.PublicId, item.Dataset, item.ImportedRows, item.CreatedAtUtc)).ToListAsync(cancellationToken);
    }

    public async Task<ImportPreviewResponse> RunAsync(ClaimsPrincipal user, string dataset, IFormFile file, bool commit, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var template = Templates.SingleOrDefault(item => item.Dataset == dataset)
            ?? throw new KeyNotFoundException("The import template was not found.");
        if (file.Length is <= 0 or > ImportFileReader.MaximumBytes)
            throw new InvalidOperationException("Upload a CSV or Excel file of up to 2 MB.");

        await using var stream = new MemoryStream((int)file.Length);
        await file.CopyToAsync(stream, cancellationToken);
        var bytes = stream.ToArray();
        var data = ImportFileReader.Read(bytes, file.FileName);
        if (!data[0].Select(item => item.Trim()).SequenceEqual(template.Columns, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("The column headers must match the selected import template.");

        await using var transaction = commit ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var hash = Convert.ToHexString(SHA256.HashData(bytes));
        if (commit && await db.ImportRuns.AnyAsync(item => item.InstitutionId == institutionId && item.Dataset == dataset && item.FileHash == hash, cancellationToken))
            throw new InvalidOperationException("This file was already imported for this dataset.");

        var errors = new List<ImportRowError>();
        var records = new List<EntityBase>();
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 1; index < data.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var row = data[index];
                if (row.Length != template.Columns.Length) throw new InvalidOperationException("The number of columns does not match the template.");
                records.Add(await ParseRowAsync(institutionId, dataset, row, keys, cancellationToken));
            }
            catch (InvalidOperationException error)
            {
                errors.Add(new(index + 1, error.Message));
            }
        }

        var imported = 0;
        if (commit && errors.Count == 0)
        {
            Guid.TryParse(user.FindFirstValue("sub"), out var actorPublicId);
            db.AddRange(records);
            db.ImportRuns.Add(new ImportRun
            {
                InstitutionId = institutionId,
                ActorPublicId = actorPublicId,
                Dataset = dataset,
                FileHash = hash,
                ImportedRows = records.Count
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction!.CommitAsync(cancellationToken);
            imported = records.Count;
        }
        return new(data.Count - 1, errors, data.Skip(1).Take(8).ToArray(), imported);
    }

    private async Task<EntityBase> ParseRowAsync(long institutionId, string dataset, string[] cells, HashSet<string> keys, CancellationToken token)
    {
        string Code(int index) => Text(cells[index], 40).ToUpperInvariant();
        string Name(int index) => Text(cells[index], 160);
        var code = Code(0);
        switch (dataset)
        {
            case "campuses":
                EnsureUnique(keys, code, await db.Campuses.AnyAsync(item => item.InstitutionId == institutionId && item.Code == code, token));
                return new Campus { InstitutionId = institutionId, Code = code, Name = Name(1) };
            case "colleges":
                EnsureUnique(keys, code, await db.Colleges.AnyAsync(item => item.InstitutionId == institutionId && item.Code == code, token));
                return new College
                {
                    InstitutionId = institutionId,
                    Code = code,
                    Name = Name(1),
                    CampusId = string.IsNullOrWhiteSpace(cells[2]) ? null : await CampusAsync(institutionId, Code(2), token)
                };
            case "departments":
                EnsureUnique(keys, code, await db.Departments.AnyAsync(item => item.InstitutionId == institutionId && item.Code == code, token));
                var collegeCode = cells[2].Trim().ToUpperInvariant();
                var college = collegeCode.Length == 0 ? (long?)null : await db.Colleges.Where(item => item.InstitutionId == institutionId && item.Code == collegeCode)
                    .Select(item => (long?)item.Id).SingleOrDefaultAsync(token) ?? throw new InvalidOperationException("The college code was not found.");
                return new Department { InstitutionId = institutionId, Code = code, Name = Name(1), CollegeId = college };
            case "programs":
                EnsureUnique(keys, code, await db.Programs.AnyAsync(item => item.InstitutionId == institutionId && item.Code == code, token));
                var departmentCode = cells[4].Trim().ToUpperInvariant();
                var department = departmentCode.Length == 0 ? (long?)null : await db.Departments.Where(item => item.InstitutionId == institutionId && item.Code == departmentCode)
                    .Select(item => (long?)item.Id).SingleOrDefaultAsync(token) ?? throw new InvalidOperationException("The department code was not found.");
                return new AcademicProgram
                {
                    InstitutionId = institutionId,
                    Code = code,
                    Name = Name(1),
                    Degree = Name(2),
                    RequiredUnits = Number(cells[3], 1, 999),
                    DepartmentId = department
                };
            case "subjects":
                EnsureUnique(keys, code, await db.Subjects.AnyAsync(item => item.InstitutionId == institutionId && item.Code == code, token));
                return new Subject { InstitutionId = institutionId, Code = code, Title = Name(1), Units = Number(cells[2], 0, 99) };
            case "faculty":
                var facultyEmail = Email(cells[3]);
                EnsureUnique(keys, $"email:{facultyEmail}", await db.FacultyMembers.AnyAsync(item => item.InstitutionId == institutionId && item.Email == facultyEmail, token));
                EnsureUnique(keys, code, await db.FacultyMembers.AnyAsync(item => item.InstitutionId == institutionId && item.EmployeeNumber == code, token));
                return new FacultyMember
                {
                    InstitutionId = institutionId,
                    EmployeeNumber = code,
                    FirstName = Name(1),
                    LastName = Name(2),
                    Email = facultyEmail,
                    Department = Name(4)
                };
            case "students":
                var studentEmail = Email(cells[3]);
                EnsureUnique(keys, $"email:{studentEmail}", await db.Students.AnyAsync(item => item.Program!.InstitutionId == institutionId && item.Email == studentEmail, token));
                EnsureUnique(keys, code, await db.Students.AnyAsync(item => item.StudentNumber == code, token));
                var program = await ProgramAsync(institutionId, Code(5), token);
                return new Student
                {
                    StudentNumber = code,
                    FirstName = Text(cells[1], 100),
                    LastName = Text(cells[2], 100),
                    Email = studentEmail,
                    CampusId = await CampusAsync(institutionId, Code(4), token),
                    ProgramId = program,
                    YearLevel = Text(cells[6], 40),
                    CurriculumVersionId = await db.CurriculumVersions.Where(item => item.ProgramId == program && item.IsCurrent)
                        .Select(item => (long?)item.Id).SingleOrDefaultAsync(token)
                };
            case "offerings":
                var term = await TermAsync(institutionId, code, token);
                var campus = await CampusAsync(institutionId, Code(1), token);
                var subject = await SubjectAsync(institutionId, Code(2), token);
                var section = Code(3);
                EnsureUnique(keys, $"{term}:{campus}:{subject}:{section}", await db.ClassOfferings.AnyAsync(item =>
                    item.AcademicTermId == term && item.CampusId == campus && item.SubjectId == subject && item.SectionCode == section, token));
                return new ClassOffering { AcademicTermId = term, CampusId = campus, SubjectId = subject, SectionCode = section, Capacity = WholeNumber(cells[4], 1, 1000) };
            case "curriculum":
                var targetProgram = await ProgramAsync(institutionId, code, token);
                var label = Text(cells[1], 80);
                var version = await db.CurriculumVersions.SingleOrDefaultAsync(item => item.ProgramId == targetProgram && item.Label == label && item.PublishedAtUtc == null, token)
                    ?? throw new InvalidOperationException("A matching draft curriculum version is required.");
                var courseSubject = await SubjectAsync(institutionId, Code(2), token);
                EnsureUnique(keys, $"{version.Id}:{courseSubject}", await db.CurriculumCourses.AnyAsync(item => item.CurriculumVersionId == version.Id && item.SubjectId == courseSubject, token));
                if (!bool.TryParse(cells[5].Trim(), out var required)) throw new InvalidOperationException("Required must be true or false.");
                return new CurriculumCourse
                {
                    ProgramId = targetProgram,
                    CurriculumVersionId = version.Id,
                    SubjectId = courseSubject,
                    YearLevel = Text(cells[3], 40),
                    Semester = WholeNumber(cells[4], 1, 3),
                    IsRequired = required
                };
            default:
                var feeTerm = await TermAsync(institutionId, code, token);
                var feeProgram = string.IsNullOrWhiteSpace(cells[1]) ? (long?)null : await ProgramAsync(institutionId, Code(1), token);
                EnsureUnique(keys, $"{feeTerm}:{feeProgram}", await db.TuitionFeeSchedules.AnyAsync(item => item.AcademicTermId == feeTerm && item.ProgramId == feeProgram, token));
                return new TuitionFeeSchedule
                {
                    AcademicTermId = feeTerm,
                    ProgramId = feeProgram,
                    TuitionPerUnit = Number(cells[2], 0, 1_000_000),
                    FixedTuition = Number(cells[3], 0, 100_000_000),
                    MiscellaneousFee = Number(cells[4], 0, 100_000_000)
                };
        }
    }

    private async Task<long> CampusAsync(long institutionId, string code, CancellationToken token) =>
        await db.Campuses.Where(item => item.InstitutionId == institutionId && item.Code == code).Select(item => (long?)item.Id).SingleOrDefaultAsync(token)
        ?? throw new InvalidOperationException("The campus code was not found.");
    private async Task<long> ProgramAsync(long institutionId, string code, CancellationToken token) =>
        await db.Programs.Where(item => item.InstitutionId == institutionId && item.Code == code).Select(item => (long?)item.Id).SingleOrDefaultAsync(token)
        ?? throw new InvalidOperationException("The program code was not found.");
    private async Task<long> SubjectAsync(long institutionId, string code, CancellationToken token) =>
        await db.Subjects.Where(item => item.InstitutionId == institutionId && item.Code == code).Select(item => (long?)item.Id).SingleOrDefaultAsync(token)
        ?? throw new InvalidOperationException("The subject code was not found.");
    private async Task<long> TermAsync(long institutionId, string code, CancellationToken token) =>
        await db.AcademicTerms.Where(item => item.InstitutionId == institutionId && item.Code.ToUpper() == code).Select(item => (long?)item.Id).SingleOrDefaultAsync(token)
        ?? throw new InvalidOperationException("The academic term code was not found.");

    private static void EnsureUnique(HashSet<string> seen, string key, bool exists)
    {
        if (!seen.Add(key) || exists) throw new InvalidOperationException("The row duplicates a record in the file or the database.");
    }

    private static string Text(string input, int max)
    {
        var text = input.Trim();
        return text.Length > 0 && text.Length <= max ? text : throw new InvalidOperationException($"A required field is blank or exceeds {max} characters.");
    }

    private static string Email(string input) => MailAddress.TryCreate(input.Trim(), out var email) && email.Address == input.Trim() && email.Address.Length <= 254
        ? email.Address.ToLowerInvariant() : throw new InvalidOperationException("Enter a valid email address.");

    private static decimal Number(string input, decimal min, decimal max) =>
        decimal.TryParse(input, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
        && value >= min && value <= max && decimal.Round(value, 2) == value ? value : throw new InvalidOperationException($"Enter a number between {min} and {max} with up to two decimal places.");

    private static int WholeNumber(string input, int min, int max) =>
        int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value >= min && value <= max
        ? value : throw new InvalidOperationException($"Enter a whole number between {min} and {max}.");

    private static long GetInstitution(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId : throw new UnauthorizedAccessException("The session has no institution scope.");
}
