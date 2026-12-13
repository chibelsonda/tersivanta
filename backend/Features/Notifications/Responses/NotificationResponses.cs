namespace Tersivanta.Api.Features.Notifications.Responses;

public sealed record WorkflowNotificationResponse(Guid PublicId, string Title, string Message, DateTime CreatedAtUtc, DateTime? ReadAtUtc);
