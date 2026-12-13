using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Features.Notifications.Services;

namespace Tersivanta.Api.Features.Notifications.Controllers;

[Authorize, ApiController, Route("api/v1/notifications")]
public sealed class NotificationsController(NotificationService service) : BaseApiController
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken) => OkResponse(await service.ListAsync(User, cancellationToken));

    [HttpPost("{publicId:guid}/read")]
    public async Task<IActionResult> Read(Guid publicId, CancellationToken cancellationToken)
    {
        await service.MarkReadAsync(User, publicId, cancellationToken);
        return NoContent();
    }
}
