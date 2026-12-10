using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniNetflix.Subscriptions.DTOs;
using MiniNetflix.Subscriptions.Services;

namespace MiniNetflix.Subscriptions.Controllers;

[ApiController]
[Authorize]
[Route("api/subscriptions")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class SubscriptionsController(ISubscriptionService service) : ControllerBase
{
    [HttpGet("current")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubscriptionDto>> GetCurrent(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        return Ok(await service.GetCurrentAsync(userId, cancellationToken));
    }

    [HttpPost("upgrade")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubscriptionDto>> Upgrade(
        ChangeSubscriptionRequestDto request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        return Ok(await service.UpgradeAsync(userId, request.NewSubscriptionLevel, cancellationToken));
    }

    [HttpPut("change")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubscriptionDto>> Change(
        ChangeSubscriptionRequestDto request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        return Ok(await service.ChangeAsync(userId, request.NewSubscriptionLevel, cancellationToken));
    }

    private bool TryGetUserId(out Guid userId)
    {
        return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId != Guid.Empty;
    }
}
