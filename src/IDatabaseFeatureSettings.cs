namespace J4JSoftware.BlazorSupport;

public interface IDatabaseFeatureSettings
{
    string DefaultConnection { get; }
    bool EnableEfCoreLogging { get; }
    int BusyTimeoutMs { get; }
}
