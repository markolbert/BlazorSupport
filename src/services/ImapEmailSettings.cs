namespace J4JSoftware.BlazorSupport.Services;

public sealed record ImapEmailSettings
{
    public string? Host { get; init; }
    public int Port { get; init; } = 587;
    public string? Password { get; init; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host)
        && !string.IsNullOrWhiteSpace(Password);
}
