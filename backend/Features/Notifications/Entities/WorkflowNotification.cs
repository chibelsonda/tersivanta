using Tersivanta.Api.Features.Identity.Entities;
using Tersivanta.Api.Features.Institution.Entities;

namespace Tersivanta.Api.Features.Notifications.Entities;

public sealed class WorkflowNotification : EntityBase
{
    public long InstitutionId { get; set; }
    public long RecipientId { get; set; }
    public required string EventKey { get; set; }
    public required string Title { get; set; }
    public required string Message { get; set; }
    public DateTime? ReadAtUtc { get; set; }
    public User? Recipient { get; set; }
}
