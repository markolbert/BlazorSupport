namespace J4JSoftware.BlazorSupport;

public sealed record TwilioAuthSettings
{
    public bool Enabled { get; init; } = true;
    public string? AccountSid { get; init; }
    public string? AuthToken { get; init; }
    public string? VerifyServiceSid { get; init; }

    public bool IsConfigured =>
        Enabled
        && !string.IsNullOrWhiteSpace(AccountSid)
        && !string.IsNullOrWhiteSpace(AuthToken);
}
