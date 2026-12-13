using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Students.Entities;
using Tersivanta.Api.Features.Students.Requests;
using Tersivanta.Api.Features.Students.Responses;

namespace Tersivanta.Api.Features.Students.Services;

public sealed class StudentAcademicHistoryService(AppDbContext db)
{
    public async Task<StudentAcademicHistoryResponse> GetAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var studentId = await db.Students.Where(item => item.PublicId == publicId && item.Program!.InstitutionId == institutionId)
            .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken) ?? throw new KeyNotFoundException("The student was not found.");
        var movements = await db.StudentMovements.Where(item => item.StudentId == studentId).OrderByDescending(item => item.CreatedAtUtc)
            .Take(100).Select(item => new StudentMovementResponse(item.PublicId, item.PreviousCampus, item.PreviousProgram,
                item.Campus, item.Program, item.Reason, item.CreatedAtUtc)).ToListAsync(cancellationToken);
        var credits = await db.StudentSubjectCredits.Where(item => item.StudentId == studentId).OrderByDescending(item => item.CreatedAtUtc)
            .Take(100).Select(item => new SubjectCreditResponse(item.PublicId, item.Subject!.Code, item.Subject.Title,
                item.Origin, item.Reference, item.Units, item.CreatedAtUtc)).ToListAsync(cancellationToken);
        var subjects = await db.Subjects.Where(item => item.InstitutionId == institutionId).OrderBy(item => item.Code)
            .Take(1000).Select(item => new StudentDirectoryOption(item.PublicId, item.Code + " · " + item.Title)).ToListAsync(cancellationToken);
        return new(movements, credits, subjects);
    }

    public async Task TransferAsync(ClaimsPrincipal user, Guid publicId, TransferStudentRequest request, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var student = await db.Students.Include(item => item.Campus).Include(item => item.Program).Include(item => item.CurriculumVersion)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The student was not found.");
        var campus = await db.Campuses.SingleOrDefaultAsync(item => item.PublicId == request.CampusPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The campus was not found.");
        var program = await db.Programs.SingleOrDefaultAsync(item => item.PublicId == request.ProgramPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The program was not found.");
        if (campus.Id == student.CampusId && program.Id == student.ProgramId) return;
        if (await db.Enrollments.AnyAsync(item => item.StudentId == student.Id && item.AcademicTerm!.IsCurrent && item.Status != "Cancelled", cancellationToken))
            throw new InvalidOperationException("Resolve the student’s active enrollment before transferring their record.");
        var version = program.Id == student.ProgramId ? student.CurriculumVersion
            : await db.CurriculumVersions.SingleOrDefaultAsync(item => item.ProgramId == program.Id && item.IsCurrent, cancellationToken);

        db.StudentMovements.Add(new StudentMovement
        {
            StudentId = student.Id,
            ActorPublicId = GetActor(user),
            PreviousCampus = student.Campus!.Name,
            PreviousProgram = student.Program!.Name,
            PreviousCurriculumPublicId = student.CurriculumVersion?.PublicId,
            Campus = campus.Name,
            Program = program.Name,
            CurriculumPublicId = version?.PublicId,
            Reason = request.Reason.Trim(),
        });
        student.CampusId = campus.Id;
        student.ProgramId = program.Id;
        student.CurriculumVersion = version;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<SubjectCreditResponse> CreditAsync(ClaimsPrincipal user, Guid publicId, CreditStudentSubjectRequest request, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var student = await db.Students.SingleOrDefaultAsync(item => item.PublicId == publicId && item.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The student was not found.");
        var subject = await db.Subjects.SingleOrDefaultAsync(item => item.PublicId == request.SubjectPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The subject was not found.");
        var existing = await db.StudentSubjectCredits.SingleOrDefaultAsync(item => item.StudentId == student.Id && item.SubjectId == subject.Id, cancellationToken);
        var credit = existing ?? new StudentSubjectCredit
        {
            StudentId = student.Id,
            SubjectId = subject.Id,
            ActorPublicId = GetActor(user),
            Origin = request.Origin.Trim(),
            Reference = request.Reference.Trim(),
            Units = subject.Units,
        };
        if (existing is null)
        {
            db.StudentSubjectCredits.Add(credit);
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (credit.Origin != request.Origin.Trim() || credit.Reference != request.Reference.Trim())
        {
            throw new InvalidOperationException("The subject has already been credited from another record.");
        }
        return new(credit.PublicId, subject.Code, subject.Title, credit.Origin, credit.Reference, credit.Units, credit.CreatedAtUtc);
    }

    private static Guid GetActor(ClaimsPrincipal user) => Guid.TryParse(user.FindFirstValue("sub"), out var publicId)
        ? publicId : throw new UnauthorizedAccessException("The session user is invalid.");

    private static long GetInstitution(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId : throw new UnauthorizedAccessException("The session has no institution scope.");
}
