using System.Security.Claims;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Academic.Requests;
using Tersivanta.Api.Features.Academic.Responses;

namespace Tersivanta.Api.Features.Academic.Services;

public sealed class AcademicCatalogService(AppDbContext db)
{
    public async Task<AcademicCatalogResponse> GetAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitutionId(user);

        var institution = await db.Institutions.AsNoTracking().Where(x => x.Id == institutionId).Select(x => new AcademicInstitutionResponse(x.PublicId, x.Name, x.Type)).SingleOrDefaultAsync(cancellationToken)
            ?? throw new UnauthorizedAccessException("The institution scope is invalid.");
        var campuses = await db.Campuses.AsNoTracking().Where(x => x.InstitutionId == institutionId).OrderBy(x => x.Name).Select(x => new AcademicCampusResponse(x.PublicId, x.Name, x.Code)).ToListAsync(cancellationToken);
        var terms = await db.AcademicTerms.AsNoTracking().Where(x => x.InstitutionId == institutionId).OrderByDescending(x => x.IsCurrent).ThenByDescending(x => x.Code).Select(x => new AcademicTermResponse(x.PublicId, x.Label, x.Code, x.IsCurrent)).ToListAsync(cancellationToken);
        var programs = await db.Programs.AsNoTracking().Where(x => x.InstitutionId == institutionId).OrderBy(x => x.Code).Select(x => new AcademicProgramResponse(x.PublicId, x.Code, x.Name, x.Degree, x.RequiredUnits)).ToListAsync(cancellationToken);
        var subjects = await db.Subjects.AsNoTracking().Where(x => x.InstitutionId == institutionId).OrderBy(x => x.Code).Select(x => new AcademicSubjectResponse(x.PublicId, x.Code, x.Title, x.Units)).ToListAsync(cancellationToken);
        var curriculum = await db.CurriculumCourses.AsNoTracking()
            .Where(x => x.Program!.InstitutionId == institutionId)
            .OrderBy(x => x.Program!.Code).ThenBy(x => x.Semester).ThenBy(x => x.Sequence).ThenBy(x => x.Subject!.Code)
            .Select(x => new AcademicCurriculumCourseResponse(x.PublicId, x.Program!.PublicId, x.Subject!.PublicId, x.Subject.Code, x.Subject.Title, x.Subject.Units, x.YearLevel, x.Semester, x.IsRequired, x.Sequence, x.CurriculumVersion == null ? null : x.CurriculumVersion.PublicId))
            .ToListAsync(cancellationToken);
        var prerequisites = await db.SubjectPrerequisites.AsNoTracking()
            .Where(x => x.Subject!.InstitutionId == institutionId)
            .OrderBy(x => x.Subject!.Code).ThenBy(x => x.PrerequisiteSubject!.Code)
            .Select(x => new AcademicPrerequisiteResponse(x.PublicId, x.Subject!.PublicId, x.PrerequisiteSubject!.PublicId, x.Subject.Code, x.PrerequisiteSubject.Code, x.IsCorequisite))
            .ToListAsync(cancellationToken);

        var versions = await db.CurriculumVersions.AsNoTracking().Where(item => item.Program!.InstitutionId == institutionId)
            .OrderByDescending(item => item.IsCurrent).ThenByDescending(item => item.CreatedAtUtc)
            .Select(item => new CurriculumVersionResponse(item.PublicId, item.Program!.PublicId, item.Label, item.IsCurrent, item.PublishedAtUtc))
            .ToListAsync(cancellationToken);
        return new(institution, campuses, terms, programs, subjects, curriculum, prerequisites, versions);
    }

    public async Task<AcademicCatalogResponse> CreateVersionAsync(ClaimsPrincipal user, CreateCurriculumVersionRequest request, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitutionId(user);
        var program = await db.Programs.SingleOrDefaultAsync(item => item.PublicId == request.ProgramPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The program was not found.");
        var version = new CurriculumVersion { ProgramId = program.Id, Label = request.Label.Trim() };
        db.CurriculumVersions.Add(version);
        if (request.CopyFromPublicId is Guid sourceId)
        {
            var source = await db.CurriculumVersions.SingleOrDefaultAsync(item => item.PublicId == sourceId && item.ProgramId == program.Id, cancellationToken)
                ?? throw new KeyNotFoundException("The source curriculum was not found.");
            var courses = await db.CurriculumCourses.AsNoTracking().Where(item => item.CurriculumVersionId == source.Id).ToListAsync(cancellationToken);
            db.CurriculumCourses.AddRange(courses.Select(item => new CurriculumCourse
            {
                ProgramId = program.Id,
                CurriculumVersion = version,
                SubjectId = item.SubjectId,
                YearLevel = item.YearLevel,
                Semester = item.Semester,
                IsRequired = item.IsRequired,
                Sequence = item.Sequence,
            }));
        }
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(user, cancellationToken);
    }

    public async Task<AcademicCatalogResponse> PublishVersionAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var version = await db.CurriculumVersions.SingleOrDefaultAsync(item => item.PublicId == publicId && item.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The curriculum version was not found.");
        if (version.IsCurrent) return await GetAsync(user, cancellationToken);
        if (!await db.CurriculumCourses.AnyAsync(item => item.CurriculumVersionId == version.Id, cancellationToken))
            throw new InvalidOperationException("Add courses before publishing this curriculum.");

        await db.CurriculumVersions.Where(item => item.ProgramId == version.ProgramId && item.IsCurrent)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.IsCurrent, false), cancellationToken);
        version.IsCurrent = true;
        version.PublishedAtUtc ??= DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(user, cancellationToken);
    }

    public async Task<AcademicCatalogResponse> AddCurriculumCourseAsync(ClaimsPrincipal user, AddCurriculumCourseRequest request, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitutionId(user);
        var program = await db.Programs.SingleOrDefaultAsync(x => x.PublicId == request.ProgramPublicId && x.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The academic program was not found.");
        var subject = await db.Subjects.SingleOrDefaultAsync(x => x.PublicId == request.SubjectPublicId && x.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The subject was not found.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var version = await db.CurriculumVersions.SingleOrDefaultAsync(item => item.PublicId == request.CurriculumVersionPublicId && item.ProgramId == program.Id, cancellationToken)
            ?? throw new InvalidOperationException("Select a draft curriculum version.");
        if (version.PublishedAtUtc != null) throw new InvalidOperationException("Published curricula are fixed. Create a new version to make changes.");
        if (await db.CurriculumCourses.AnyAsync(x => x.CurriculumVersionId == version.Id && x.SubjectId == subject.Id, cancellationToken))
        {
            throw new InvalidOperationException("The subject is already assigned to this program curriculum.");
        }

        var sequence = request.Sequence == 0
            ? await db.CurriculumCourses.Where(x => x.CurriculumVersionId == version.Id && x.Semester == request.Semester).Select(x => (int?)x.Sequence).MaxAsync(cancellationToken) is { } max ? max + 1 : 1
            : request.Sequence;
        db.CurriculumCourses.Add(new CurriculumCourse
        {
            ProgramId = program.Id,
            CurriculumVersionId = version.Id,
            SubjectId = subject.Id,
            YearLevel = request.YearLevel.Trim(),
            Semester = request.Semester,
            IsRequired = request.IsRequired,
            Sequence = sequence,
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(user, cancellationToken);
    }

    public async Task<AcademicCatalogResponse> RemoveCurriculumCourseAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var course = await db.CurriculumCourses.Include(item => item.CurriculumVersion).SingleOrDefaultAsync(x => x.PublicId == publicId && x.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The curriculum course was not found.");
        if (course.CurriculumVersion is null || course.CurriculumVersion.PublishedAtUtc != null)
            throw new InvalidOperationException("Published curricula cannot be edited.");
        db.CurriculumCourses.Remove(course);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(user, cancellationToken);
    }

    public async Task<AcademicCatalogResponse> AddPrerequisiteAsync(ClaimsPrincipal user, AddSubjectPrerequisiteRequest request, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitutionId(user);
        var subject = await db.Subjects.SingleOrDefaultAsync(x => x.PublicId == request.SubjectPublicId && x.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The subject was not found.");
        var prerequisite = await db.Subjects.SingleOrDefaultAsync(x => x.PublicId == request.PrerequisiteSubjectPublicId && x.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The prerequisite subject was not found.");
        if (await db.SubjectPrerequisites.AnyAsync(x => x.SubjectId == subject.Id && x.PrerequisiteSubjectId == prerequisite.Id, cancellationToken))
        {
            throw new InvalidOperationException("That prerequisite is already assigned.");
        }
        if (!request.IsCorequisite && await CreatesPrerequisiteCycleAsync(subject.Id, prerequisite.Id, institutionId, cancellationToken))
        {
            throw new InvalidOperationException("That prerequisite would create a circular dependency.");
        }

        db.SubjectPrerequisites.Add(new SubjectPrerequisite { SubjectId = subject.Id, PrerequisiteSubjectId = prerequisite.Id, IsCorequisite = request.IsCorequisite });
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(user, cancellationToken);
    }

    public async Task<AcademicCatalogResponse> RemovePrerequisiteAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitutionId(user);
        var prerequisite = await db.SubjectPrerequisites.SingleOrDefaultAsync(x => x.PublicId == publicId && x.Subject!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The subject prerequisite was not found.");
        db.SubjectPrerequisites.Remove(prerequisite);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(user, cancellationToken);
    }

    private async Task<bool> CreatesPrerequisiteCycleAsync(long subjectId, long prerequisiteSubjectId, long institutionId, CancellationToken cancellationToken)
    {
        var edges = await db.SubjectPrerequisites.AsNoTracking().Where(item => !item.IsCorequisite && item.Subject!.InstitutionId == institutionId).ToListAsync(cancellationToken);
        var pending = new Queue<long>([prerequisiteSubjectId]);
        var visited = new HashSet<long>();
        while (pending.TryDequeue(out var current))
        {
            if (current == subjectId)
            {
                return true;
            }
            if (!visited.Add(current))
            {
                continue;
            }
            foreach (var edge in edges.Where(x => x.SubjectId == current))
            {
                pending.Enqueue(edge.PrerequisiteSubjectId);
            }
        }

        return false;
    }

    private static long GetInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");
}
