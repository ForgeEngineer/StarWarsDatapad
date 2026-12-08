using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using StarWarsDatapad.Application.Swapi;

namespace StarWarsDatapad.Api.ErrorHandling;

/// <summary>
/// Maps <see cref="SwapiUnavailableException"/> (SWAPI down, slow or returning garbage) to a 502 ProblemDetails.
/// The response is deliberately generic: the exception's message and inner exception can carry upstream URLs and
/// error text, so they go to the log only. Any other exception is left to the default 500 handling.
/// </summary>
public sealed partial class SwapiUnavailableExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<SwapiUnavailableExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not SwapiUnavailableException)
        {
            return false;
        }

        // Warning, not Error: an upstream outage is expected from time to time and is not a bug in this service.
        LogSwapiUnavailable(logger, httpContext.Request.Path, exception);

        httpContext.Response.StatusCode = StatusCodes.Status502BadGateway;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status502BadGateway,
                Title = "Star Wars API is unavailable",
                Detail = "The Star Wars API could not be reached or returned an error. Please try again later.",
            },
        });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "SWAPI is unavailable while handling {Path}; returning 502.")]
    private static partial void LogSwapiUnavailable(ILogger logger, PathString path, Exception exception);
}
