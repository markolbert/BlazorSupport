namespace J4JSoftware.BlazorSupport;

public sealed record GoogleAuthSettings
{
    public bool Enabled { get; init; } = true;
    public string? ClientId { get; init; }
    public string? ClientSecret { get; init; }

    public bool IsConfigured =>
        Enabled
        && !string.IsNullOrWhiteSpace(ClientId)
        && !string.IsNullOrWhiteSpace(ClientSecret);
}
