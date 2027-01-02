using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorSupport;

public static class AuthFeatureServiceCollectionExtensions
{
    public static AuthFeatureSettings AddAuthFeatureSettings(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = AuthFeatureSettings.SectionName)
    {
        var section = configuration.GetSection(sectionName);
        if (!section.Exists())
        {
            var disabled = new AuthFeatureSettings { Enabled = false };
            services.AddSingleton<IAuthFeatureSettings>(disabled);
            return disabled;
        }

        var settings = section.Get<AuthFeatureSettings>() ?? new AuthFeatureSettings { Enabled = false };

        if (settings.Enabled && !settings.HasAnySignInMethod)
        {
            throw new InvalidOperationException(
                $"Configuration section '{sectionName}' is enabled, but no authentication method is configured. " +
                "Enable at least one of PasswordEnabled, PasskeysEnabled, or Google (with ClientId and ClientSecret).");
        }

        services.AddSingleton<IAuthFeatureSettings>(settings);
        return settings;
    }
}

