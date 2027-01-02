namespace J4JSoftware.BlazorSupport.Middleware;

public interface IMaintenanceModeSettings
{
    bool Enabled { get; }
    string MaintenancePagePath { get; }
}
