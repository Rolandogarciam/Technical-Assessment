using Microsoft.AspNetCore.Mvc;
using Northgate.Domain.Errors;

namespace Northgate.Api.Errors;

// Turns model-binding failures (malformed JSON, wrong JSON types) into the standard validation problem.
public static class InvalidModelState
{
    public static IActionResult ToProblem(ActionContext context)
    {
        var errors = context.ModelState
            .Where(e => e.Value is { Errors.Count: > 0 })
            .Select(e => new FieldError(ToFieldName(e.Key), "INVALID_FORMAT", FieldMessage(e.Key)))
            .Where(e => e.Field.Length > 0)
            .DistinctBy(e => e.Field)
            .ToList();

        var problem = errors.Count > 0
            ? Problems.Validation(context.HttpContext, errors)
            : Problems.Create(context.HttpContext, 400, "VALIDATION_FAILED", "The request could not be read.", "The request body is missing or is not valid JSON.");

        return new ObjectResult(problem) { StatusCode = 400, ContentTypes = { Problems.ContentType } };
    }

    // System.Text.Json reports paths like "$.insuredValue"; the root "$" or the parameter name means the whole body.
    private static string ToFieldName(string key) =>
        key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : "";

    private static string FieldMessage(string key) => $"{ToFieldName(key)} has an invalid format.";
}
