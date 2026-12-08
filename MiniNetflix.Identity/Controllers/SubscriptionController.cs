using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniNetflix.Identity.DTOs;
using MiniNetflix.Identity.Errors;
using MiniNetflix.Identity.Services.Interfaces;

namespace MiniNetflix.Identity.Controllers;

/// <summary>Доступ к подписке текущего пользователя для проверки HTTP-клиента.</summary>
[ApiController]
[Authorize]
[Route("api/subscription")]
public class SubscriptionController : ControllerBase
{
    private readonly ISubscriptionClient _subscriptionClient;

    public SubscriptionController(ISubscriptionClient subscriptionClient)
    {
        _subscriptionClient = subscriptionClient;
    }

    [HttpGet]
    public async Task<ActionResult<SubscriptionDto>> Get()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var subscription = await _subscriptionClient.GetSubscriptionAsync(userId);
        if (subscription == null)
            throw new NotFoundException("subscription_not_found", "Подписка пользователя не найдена");

        return Ok(subscription);
    }

    [HttpPut]
    public async Task<ActionResult<SubscriptionDto>> Change(ChangeSubscriptionRequestDto request)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        return Ok(await _subscriptionClient.ChangeSubscriptionAsync(userId, request));
    }
}
