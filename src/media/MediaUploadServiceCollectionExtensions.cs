using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorSupport;

public static class MediaUploadServiceCollectionExtensions
{
    public static MediaUploadSettings AddMediaUploadFeature(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = MediaUploadSettings.SectionName)
    {
        var section = configuration.GetSection(sectionName);
        if (!section.Exists())
        {
            var disabled = new MediaUploadSettings { Enabled = false };
            services.AddSingleton<IMediaUploadSettings>(disabled);
            return disabled;
        }

        var settings = section.Get<MediaUploadSettings>() ?? new MediaUploadSettings { Enabled = false };
        services.AddSingleton<IMediaUploadSettings>(settings);
        return settings;
    }
}

