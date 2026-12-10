using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MiniNetflix.Subscriptions.Errors;

public sealed class SubscriptionNotFoundException() : Exception("Подписка не найдена.");

public sealed class InvalidSubscriptionLevelException(string message) : Exception(message);

public sealed class SubscriptionConflictException(string message, Exception? inner = null) : Exception(message, inner)
{
    public static SubscriptionConflictException ConcurrentChange(Exception inner)
    {
        return new SubscriptionConflictException("Подписка была изменена другим запросом. Получите её текущее состояние.", inner);
    }
}

public sealed class SubscriptionExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var status = exception switch
        {
            InvalidSubscriptionLevelException => StatusCodes.Status400BadRequest,
            SubscriptionNotFoundException => StatusCodes.Status404NotFound,
            SubscriptionConflictException => StatusCodes.Status409Conflict,
            _ => 0
        };

        if (status == 0)
            return false;

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = exception.Message
        }, cancellationToken);
        return true;
    }
}
