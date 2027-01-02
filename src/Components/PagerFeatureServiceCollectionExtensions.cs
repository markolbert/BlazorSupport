using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorSupport;

public static class PagerFeatureServiceCollectionExtensions
{
    public static PagerFeatureSettings AddPagerFeatureSettings(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = PagerFeatureSettings.SectionName)
    {
        var section = configuration.GetSection(sectionName);
        var settings = section.Exists()
            ? section.Get<PagerFeatureSettings>() ?? new PagerFeatureSettings()
            : new PagerFeatureSettings();

        services.AddSingleton<IPagerFeatureSettings>(settings);
        return settings;
    }
}

