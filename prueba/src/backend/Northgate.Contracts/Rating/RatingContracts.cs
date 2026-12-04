namespace Northgate.Contracts.Rating;

public sealed record BusinessTypeDto(string Code, string Label, decimal RatePerThousand);

public sealed record ReviewConditionDto(string Code, string Description);

public sealed record ReviewRulesDto(bool Enabled, string Version, decimal LargeSumInsuredThreshold, IReadOnlyList<string> HazardousTrades,
    decimal HazardousTradeThreshold, IReadOnlyList<ReviewConditionDto> Conditions);

/// <summary>Start dates a new quote accepts, from the server's business date.</summary>
public sealed record StartDateWindowDto(DateOnly Today, DateOnly Earliest, DateOnly Latest);
