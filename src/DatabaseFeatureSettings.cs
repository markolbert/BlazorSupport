namespace J4JSoftware.BlazorSupport;

public sealed record DatabaseFeatureSettings : IDatabaseFeatureSettings
{
    public const string SectionName = "Database";

    public string DefaultConnection { get; init; } = string.Empty;
    public bool EnableEfCoreLogging { get; init; }
    public int BusyTimeoutMs { get; init; } = 5000;
}

