using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Northgate.Domain.Errors;

namespace Northgate.Api.Errors;

public static class Problems
{
    public const string ContentType = "application/problem+json";

    private static readonly Dictionary<int, (string Code, string Title)> ByStatus = new()
    {
        [400] = ("VALIDATION_FAILED", "The request has invalid fields."),
        [404] = ("NOT_FOUND", "Resource not found."),
        [405] = ("METHOD_NOT_ALLOWED", "The method is not allowed for this resource."),
        [415] = ("UNSUPPORTED_MEDIA_TYPE", "The request body must be JSON."),
        [500] = ("INTERNAL_ERROR", "An unexpected error occurred."),
    };

    public static ProblemDetails Validation(HttpContext http, IReadOnlyList<FieldError> errors) =>
        Create(http, 400, "VALIDATION_FAILED", "The request has invalid fields.",
            errors.Count == 1 ? "1 field is invalid." : $"{errors.Count} fields are invalid.", errors);

    public static ProblemDetails Create(HttpContext http, int status, string code, string title, string detail, IReadOnlyList<FieldError>? errors = null)
    {
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        Complete(problem, http, code, errors);
        return problem;
    }

    // Fills the extension fields every error must carry; also used for framework-generated problems (e.g. unmatched routes).
    public static void Complete(ProblemDetails problem, HttpContext http, string? code = null, IReadOnlyList<FieldError>? errors = null)
    {
        var status = problem.Status ?? 500;
        var defaults = ByStatus.TryGetValue(status, out var known) ? known : (Code: "ERROR", Title: "The request failed.");

        code ??= problem.Extensions.TryGetValue("code", out var existing) && existing is string s ? s : defaults.Code;
        problem.Title ??= defaults.Title;
        problem.Type = $"https://northgate.example/errors/{code.ToLowerInvariant().Replace('_', '-')}";
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = Activity.Current?.Id ?? http.TraceIdentifier;
        if (errors is not null || !problem.Extensions.ContainsKey("errors"))
            problem.Extensions["errors"] = errors ?? [];
    }
}
