namespace J4JSoftware.BlazorSupport;

public interface ILinuxFeatureSettings
{
    bool Enabled { get; }
    string KeyPath { get; }
    string AppName { get; }
    bool ClearKnownNetworksAndProxies { get; }
}
