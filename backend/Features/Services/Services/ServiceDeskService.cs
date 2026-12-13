using System.Security.Claims;
using Tersivanta.Api.Common.Security;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Notifications.Services;
using Tersivanta.Api.Features.Services.Entities;
using Tersivanta.Api.Features.Services.Requests;
using Tersivanta.Api.Features.Services.Responses;

namespace Tersivanta.Api.Features.Services.Services;

public sealed class ServiceDeskService(AppDbContext db, NotificationService notifications)
{
    public async Task<ServiceOverviewResponse> GetOverviewAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var term = await db.AcademicTerms.AsNoTracking()
            .SingleOrDefaultAsync(item => item.InstitutionId == institutionId && item.IsCurrent, cancellationToken);
        var students = await db.Students.AsNoTracking()
            .Where(item => item.Status == "Active" && item.Program!.InstitutionId == institutionId)
            .OrderBy(item => item.LastName)
            .ThenBy(item => item.FirstName)
            .Select(item => new ServiceStudentResponse(item.PublicId, item.StudentNumber, item.FirstName + " " + item.LastName))
            .ToListAsync(cancellationToken);
        var requests = await db.ServiceRequests.AsNoTracking()
            .Include(item => item.Student)
            .Where(item => item.InstitutionId == institutionId)
            .OrderBy(item => item.Status == "Requested" ? 0 : 1)
            .ThenByDescending(item => item.RequestedAtUtc)
            .Select(ToServiceRequestResponseExpression())
            .ToListAsync(cancellationToken);
        var clearances = await db.Clearances.AsNoTracking()
            .Include(item => item.Student)
            .Include(item => item.AcademicTerm)
            .Where(item => item.InstitutionId == institutionId && (term == null || item.AcademicTermId == term.Id))
            .OrderBy(item => item.Status == "Pending" ? 0 : 1)
            .ThenBy(item => item.Office)
            .Select(ToClearanceResponseExpression())
            .ToListAsync(cancellationToken);
        var announcements = await db.ServiceAnnouncements.AsNoTracking()
            .Where(item => item.InstitutionId == institutionId)
            .OrderBy(item => item.Status == "Draft" ? 0 : 1)
            .ThenByDescending(item => item.PublishedAtUtc ?? item.CreatedAtUtc)
            .Select(item => new ServiceAnnouncementResponse(item.PublicId, item.Title, item.Message, item.Audience, item.Status, item.PublishedAtUtc, item.ExpiresAtUtc))
            .ToListAsync(cancellationToken);
        return new(term?.Label, students, requests, clearances, announcements);
    }

    public async Task<ServiceRequestResponse> CreateRequestAsync(ClaimsPrincipal user, CreateServiceRequestRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var student = await FindStudentAsync(request.StudentPublicId, institutionId, cancellationToken);
        var entity = new ServiceRequest
        {
            InstitutionId = institutionId,
            StudentId = student.Id,
            ServiceType = request.ServiceType.Trim(),
            Description = request.Description.Trim(),
        };
        db.ServiceRequests.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return ToServiceRequestResponse(entity, student);
    }

    public async Task<ServiceRequestResponse> UpdateRequestAsync(ClaimsPrincipal user, Guid publicId, UpdateServiceRequestRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var entity = await db.ServiceRequests.Include(item => item.Student)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The service request was not found in the authorized scope.");
        entity.Status = NormalizeServiceStatus(request.Status);
        entity.Notes = request.Notes?.Trim() ?? "";
        entity.ResolvedAtUtc = entity.Status is "Completed" or "Rejected" ? entity.ResolvedAtUtc ?? DateTime.UtcNow : null;
        entity.HandledByUserId = entity.Status is "Completed" or "Rejected" ? await GetUserIdAsync(user, institutionId, cancellationToken) : null;
        await db.SaveChangesAsync(cancellationToken);
        return ToServiceRequestResponse(entity, entity.Student!);
    }

    public async Task<ClearanceResponse> CreateClearanceAsync(ClaimsPrincipal user, CreateClearanceRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var office = user.FindFirstValue(InstitutionAccess.ClearanceOfficeClaim);
        if (office is not null && !office.Equals(request.Office.Trim(), StringComparison.Ordinal))
            throw new InvalidOperationException("The requested office is outside your clearance scope.");
        var term = await db.AcademicTerms.SingleOrDefaultAsync(item => item.InstitutionId == institutionId && item.IsCurrent, cancellationToken)
            ?? throw new InvalidOperationException("There is no current academic term for this institution.");
        var student = await FindStudentAsync(request.StudentPublicId, institutionId, cancellationToken);
        var entity = await db.Clearances.Include(item => item.Student).Include(item => item.AcademicTerm)
            .SingleOrDefaultAsync(item => item.InstitutionId == institutionId && item.StudentId == student.Id && item.AcademicTermId == term.Id && item.Office == request.Office.Trim(), cancellationToken);
        if (entity is null)
        {
            entity = new Clearance
            {
                InstitutionId = institutionId,
                StudentId = student.Id,
                AcademicTermId = term.Id,
                Office = request.Office.Trim(),
                Notes = request.Notes?.Trim() ?? "",
                Student = student,
                AcademicTerm = term,
            };
            db.Clearances.Add(entity);
            await db.SaveChangesAsync(cancellationToken);
        }

        return ToClearanceResponse(entity, student, term);
    }

    public async Task<ClearanceResponse> ClearAsync(ClaimsPrincipal user, Guid publicId, ClearClearanceRequest request, CancellationToken cancellationToken)
    {
        if (user.IsInRole("student_services") && string.IsNullOrWhiteSpace(user.FindFirstValue(InstitutionAccess.ClearanceOfficeClaim)))
            throw new InvalidOperationException("An assigned clearance office is required to approve clearances.");
        var institutionId = RequireInstitutionId(user);
        var entity = await db.Clearances.Include(item => item.Student).Include(item => item.AcademicTerm)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The clearance was not found in the authorized scope.");
        if (entity.Status != "Cleared")
        {
            entity.Status = "Cleared";
            entity.Notes = string.IsNullOrWhiteSpace(request.Notes) ? entity.Notes : request.Notes.Trim();
            entity.ClearedAtUtc = DateTime.UtcNow;
            await notifications.QueueForStudentAsync(entity.StudentId, $"clearance:{entity.PublicId}:Cleared",
                "Clearance updated", "An office cleared one of your requirements.", cancellationToken);
            entity.ClearedByUserId = await GetUserIdAsync(user, institutionId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        return ToClearanceResponse(entity, entity.Student!, entity.AcademicTerm!);
    }

    public async Task<ServiceAnnouncementResponse> CreateAnnouncementAsync(ClaimsPrincipal user, CreateAnnouncementRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var announcement = new ServiceAnnouncement
        {
            InstitutionId = institutionId,
            CreatedByUserId = await GetUserIdAsync(user, institutionId, cancellationToken),
            Title = request.Title.Trim(),
            Message = request.Message.Trim(),
            Audience = request.Audience.Trim(),
            ExpiresAtUtc = request.ExpiresAtUtc,
        };
        db.ServiceAnnouncements.Add(announcement);
        await db.SaveChangesAsync(cancellationToken);
        return ToAnnouncementResponse(announcement);
    }

    public async Task<ServiceAnnouncementResponse> PublishAnnouncementAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var announcement = await db.ServiceAnnouncements.SingleOrDefaultAsync(item => item.PublicId == publicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The service announcement was not found in the authorized scope.");
        announcement.Status = "Published";
        announcement.PublishedAtUtc ??= DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return ToAnnouncementResponse(announcement);
    }

    private async Task<Features.Students.Entities.Student> FindStudentAsync(Guid publicId, long institutionId, CancellationToken cancellationToken) =>
        await db.Students.SingleOrDefaultAsync(item => item.PublicId == publicId && item.Program!.InstitutionId == institutionId, cancellationToken)
        ?? throw new KeyNotFoundException("The student was not found in the authorized scope.");

    private static ServiceRequestResponse ToServiceRequestResponse(ServiceRequest request, Features.Students.Entities.Student student) => new(
        request.PublicId,
        student.PublicId,
        student.StudentNumber,
        student.FirstName + " " + student.LastName,
        request.ServiceType,
        request.Description,
        request.Status,
        request.Notes,
        request.RequestedAtUtc,
        request.ResolvedAtUtc);

    private static System.Linq.Expressions.Expression<Func<ServiceRequest, ServiceRequestResponse>> ToServiceRequestResponseExpression() =>
        request => new(request.PublicId, request.Student!.PublicId, request.Student.StudentNumber, request.Student.FirstName + " " + request.Student.LastName, request.ServiceType, request.Description, request.Status, request.Notes, request.RequestedAtUtc, request.ResolvedAtUtc);

    private static ClearanceResponse ToClearanceResponse(Clearance clearance, Features.Students.Entities.Student student, Features.Institution.Entities.AcademicTerm term) => new(
        clearance.PublicId,
        student.PublicId,
        student.StudentNumber,
        student.FirstName + " " + student.LastName,
        term.PublicId,
        term.Label,
        clearance.Office,
        clearance.Status,
        clearance.Notes,
        clearance.RequestedAtUtc,
        clearance.ClearedAtUtc);

    private static ServiceAnnouncementResponse ToAnnouncementResponse(ServiceAnnouncement announcement) => new(
        announcement.PublicId,
        announcement.Title,
        announcement.Message,
        announcement.Audience,
        announcement.Status,
        announcement.PublishedAtUtc,
        announcement.ExpiresAtUtc);

    private static System.Linq.Expressions.Expression<Func<Clearance, ClearanceResponse>> ToClearanceResponseExpression() =>
        clearance => new(clearance.PublicId, clearance.Student!.PublicId, clearance.Student.StudentNumber, clearance.Student.FirstName + " " + clearance.Student.LastName, clearance.AcademicTerm!.PublicId, clearance.AcademicTerm.Label, clearance.Office, clearance.Status, clearance.Notes, clearance.RequestedAtUtc, clearance.ClearedAtUtc);

    private static string NormalizeServiceStatus(string status) => status.Trim() switch
    {
        var value when value.Equals("In progress", StringComparison.OrdinalIgnoreCase) => "In progress",
        var value when value.Equals("Completed", StringComparison.OrdinalIgnoreCase) => "Completed",
        var value when value.Equals("Rejected", StringComparison.OrdinalIgnoreCase) => "Rejected",
        _ => "Requested",
    };

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");

    private async Task<long?> GetUserIdAsync(ClaimsPrincipal user, long institutionId, CancellationToken cancellationToken) =>
        Guid.TryParse(user.FindFirstValue("sub"), out var publicId)
            ? await db.Users.Where(item => item.PublicId == publicId && item.InstitutionId == institutionId).Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken)
            : null;
}
