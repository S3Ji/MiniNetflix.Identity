using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MiniNetflix.Content.Errors;

public sealed class MovieNotFoundException() : Exception("Фильм не найден.") { }

public sealed class MovieAccessDeniedException()
    : Exception("Подписка не даёт доступа к этому фильму.") { }

public sealed class MovieExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var status = exception switch
        {
            MovieNotFoundException => StatusCodes.Status404NotFound,
            MovieAccessDeniedException => StatusCodes.Status403Forbidden,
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
