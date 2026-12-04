using Microsoft.Extensions.Options;

namespace J4JSoftware.BlazorEmailBased.Services;

public sealed class SiteSettingsService<TSettings> : IDisposable
where TSettings: SiteSettingsBase
{
    public event Action? Changed;

    private readonly IDisposable? _subscription;

    public SiteSettingsService( IOptionsMonitor<TSettings> monitor )
    {
        Current = monitor.CurrentValue;

        _subscription = monitor.OnChange( updated =>
        {
            // Ignore duplicate file-watcher fires if values didn't actually change
            if( updated == Current ) return;

            Current = updated;
            Changed?.Invoke();
        } );
    }

    public TSettings Current { get; private set; }

    public void Dispose() => _subscription?.Dispose();
}