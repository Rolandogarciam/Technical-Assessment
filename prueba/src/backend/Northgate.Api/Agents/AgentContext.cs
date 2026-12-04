using Northgate.Domain.Errors;

namespace Northgate.Api.Agents;

public sealed class AgentContext(IHttpContextAccessor accessor)
{
    public const string Header = "X-Agent-Id";
    public const int MinLength = 2;
    public const int MaxLength = 80;

    public string RequireAgent()
    {
        var value = accessor.HttpContext?.Request.Headers[Header].ToString().Trim();
        if (string.IsNullOrEmpty(value))
            throw new ValidationException([new FieldError(Header, "AGENT_REQUIRED", "Set the agent you are acting as before making changes.")]);
        if (value.Length is < MinLength or > MaxLength)
            throw new ValidationException([new FieldError(Header, "AGENT_LENGTH", $"Agent id must be between {MinLength} and {MaxLength} characters.")]);
        return value;
    }
}
