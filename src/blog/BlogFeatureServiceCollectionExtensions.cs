using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorSupport;

public static class BlogFeatureServiceCollectionExtensions
{
    public static BlogFeatureSettings AddBlogFeatureSettings(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = BlogFeatureSettings.SectionName)
    {
        var section = configuration.GetSection(sectionName);
        if (!section.Exists())
        {
            var disabled = new BlogFeatureSettings { Enabled = false };
            services.AddSingleton<IBlogFeatureSettings>(disabled);
            return disabled;
        }

        var settings = section.Get<BlogFeatureSettings>() ?? new BlogFeatureSettings { Enabled = false };
        services.AddSingleton<IBlogFeatureSettings>(settings);
        return settings;
    }
}

