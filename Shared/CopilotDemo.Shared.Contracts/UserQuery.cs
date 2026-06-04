namespace CopilotDemo.Shared.Contracts;

public record UserQuery
{
    public string? Search { get; init; }       // matches name/email/username (case-insensitive)
    public string? Department { get; init; }    // exact-ish filter
    public int Page { get; init; } = 1;         // 1-based
    public int PageSize { get; init; } = 20;    // clamp 1..100
}
