namespace J4JSoftware.BlazorSupport;

public sealed record LinuxFeatureSettings : ILinuxFeatureSettings
{
    public const string SectionName = "Linux";

    public bool Enabled { get; init; } = true;
    public string KeyPath { get; init; } = string.Empty;
    public string AppName { get; init; } = string.Empty;
    public bool ClearKnownNetworksAndProxies { get; init; } = true;
}

