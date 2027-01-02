using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorSupport.Middleware;

public static class MaintenanceModeExtensions
{
    public static MaintenanceModeSettings AddMaintenanceModeFeature(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = MaintenanceModeSettings.SectionName)
    {
        var section = configuration.GetSection(sectionName);
        var settings = section.Exists()
            ? section.Get<MaintenanceModeSettings>() ?? new MaintenanceModeSettings()
            : new MaintenanceModeSettings();

        services.AddSingleton<IMaintenanceModeSettings>(settings);
        return settings;
    }

    public static IApplicationBuilder UseMaintenanceMode(this IApplicationBuilder app)
    {
        var settings = app.ApplicationServices.GetService<IMaintenanceModeSettings>();
        if (settings?.Enabled == true)
        {
            app.UseMiddleware<MaintenanceMiddleware>();
        }

        return app;
    }
}

