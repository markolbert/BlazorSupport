using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorSupport;

public static class DatabaseFeatureExtensions
{
    public static DatabaseFeatureSettings AddDatabaseFeatureSettings(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = DatabaseFeatureSettings.SectionName)
    {
        var section = configuration.GetSection(sectionName);
        if (!section.Exists())
        {
            throw new InvalidOperationException(
                $"Missing required configuration section '{sectionName}'.");
        }

        var settings = section.Get<DatabaseFeatureSettings>()
            ?? throw new InvalidOperationException(
                $"Configuration section '{sectionName}' could not be bound to {nameof(DatabaseFeatureSettings)}.");

        if (string.IsNullOrWhiteSpace(settings.DefaultConnection))
        {
            throw new InvalidOperationException(
                $"'{sectionName}:DefaultConnection' must be configured.");
        }

        services.AddSingleton<IDatabaseFeatureSettings>(settings);
        return settings;
    }
}

