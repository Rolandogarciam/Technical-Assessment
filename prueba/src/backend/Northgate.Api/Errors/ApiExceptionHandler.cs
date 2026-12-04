using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Northgate.Domain.Errors;

namespace Northgate.Api.Errors;

public sealed class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var problem = exception switch
        {
            ValidationException v => Problems.Validation(http, v.Errors),
            DomainException d => Problems.Create(http, d.Status, d.Code, d.Title, d.Detail),
            DbUpdateConcurrencyException => Problems.Create(http, 409, "CONCURRENT_MODIFICATION", "The record was changed by someone else.",
                "Another change to this record was saved first. Reload it and try again."),
            BadHttpRequestException b => Problems.Create(http, b.StatusCode, b.StatusCode == 400 ? "VALIDATION_FAILED" : "ERROR", "The request could not be read.", b.Message),
            _ => Unexpected(http, exception),
        };

        http.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problem, Exception = exception });
    }

    private ProblemDetails Unexpected(HttpContext http, Exception exception)
    {
        logger.LogError(exception, "Unhandled exception");
        return Problems.Create(http, 500, "INTERNAL_ERROR", "An unexpected error occurred.", "The service could not complete the request. Quote the traceId when reporting this.");
    }
}
