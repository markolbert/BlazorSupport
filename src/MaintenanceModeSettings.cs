namespace J4JSoftware.BlazorSupport.Middleware;

public sealed record MaintenanceModeSettings : IMaintenanceModeSettings
{
    public const string SectionName = "MaintenanceMode";

    public bool Enabled { get; init; }
    public string MaintenancePagePath { get; init; } = "/Static/maintenance.html";
}

