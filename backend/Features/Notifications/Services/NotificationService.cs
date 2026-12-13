using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Notifications.Entities;
using Tersivanta.Api.Features.Notifications.Responses;

namespace Tersivanta.Api.Features.Notifications.Services;

public sealed class NotificationService(AppDbContext db)
{
    public async Task QueueForStudentAsync(long studentId, string eventKey, string title, string message, CancellationToken cancellationToken)
    {
        var recipient = await db.Students.AsNoTracking().Where(item => item.Id == studentId)
            .Select(item => new { item.Email, item.Program!.InstitutionId }).SingleOrDefaultAsync(cancellationToken);
        if (recipient is null) return;
        var normalizedEmail = recipient.Email.ToLowerInvariant();
        var studentAccountId = await db.Users.Where(item => item.Email == normalizedEmail && item.InstitutionId == recipient.InstitutionId
            && item.IsActive && item.Role == "student").Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken);
        if (studentAccountId is long id) await QueueAsync(recipient.InstitutionId, id, eventKey, title, message, cancellationToken);
    }

    public async Task QueueAsync(long institutionId, long recipientId, string eventKey, string title, string message, CancellationToken cancellationToken)
    {
        if (db.WorkflowNotifications.Local.Any(item => item.RecipientId == recipientId && item.EventKey == eventKey)
            || await db.WorkflowNotifications.AnyAsync(item => item.RecipientId == recipientId && item.EventKey == eventKey, cancellationToken))
            return;
        if (!await db.Users.AnyAsync(item => item.Id == recipientId && item.InstitutionId == institutionId && item.IsActive, cancellationToken))
            return;

        db.WorkflowNotifications.Add(new WorkflowNotification
        {
            InstitutionId = institutionId,
            RecipientId = recipientId,
            EventKey = eventKey,
            Title = title,
            Message = message,
        });
    }

    public Task<List<WorkflowNotificationResponse>> ListAsync(ClaimsPrincipal user, CancellationToken cancellationToken) =>
        Inbox(user).AsNoTracking().OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id).Take(100)
            .Select(item => new WorkflowNotificationResponse(item.PublicId, item.Title, item.Message, item.CreatedAtUtc, item.ReadAtUtc))
            .ToListAsync(cancellationToken);

    public async Task MarkReadAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var notice = await Inbox(user).SingleOrDefaultAsync(item => item.PublicId == publicId, cancellationToken)
            ?? throw new KeyNotFoundException("The notification was not found.");
        if (notice.ReadAtUtc != null) return;
        notice.ReadAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<WorkflowNotification> Inbox(ClaimsPrincipal user)
    {
        if (!long.TryParse(user.FindFirstValue("institution_id"), out var institutionId) || !Guid.TryParse(user.FindFirstValue("sub"), out var publicId))
            throw new UnauthorizedAccessException("The session has no institution scope.");
        return db.WorkflowNotifications.Where(item => item.InstitutionId == institutionId && item.Recipient!.PublicId == publicId);
    }
}
