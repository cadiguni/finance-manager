using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FinTrack.Api.Middleware;

/// <summary>
/// Last resort for exceptions no service turned into a <c>Result</c> failure: logs the exception with
/// the trace identifier and answers with a ProblemDetails body instead of a bare 500 with a stack trace.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private const string UserMessage = "Erro inesperado ao processar a requisicao. Tente novamente.";

    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetailsService;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IProblemDetailsService problemDetailsService)
    {
        _logger = logger;
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        _logger.LogError(
            exception,
            "Unhandled exception on {Method} {Path} (traceId {TraceId}).",
            httpContext.Request.Method,
            httpContext.Request.Path,
            httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Erro interno",
                Detail = UserMessage,
                // The frontend reads `message`; keeping it alongside ProblemDetails avoids a
                // breaking change in src/api.ts.
                Extensions = { ["message"] = UserMessage }
            }
        });
    }
}
