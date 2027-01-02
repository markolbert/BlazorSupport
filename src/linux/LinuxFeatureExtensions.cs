using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorSupport;

public static class LinuxFeatureExtensions
{
    public static LinuxFeatureSettings AddLinuxFeature(
        this IServiceCollection services,
        IConfiguration configuration,
        string? contentRootPath = null,
        string sectionName = LinuxFeatureSettings.SectionName)
    {
        var section = configuration.GetSection(sectionName);
        if (!section.Exists())
        {
            var disabled = new LinuxFeatureSettings { Enabled = false };
            services.AddSingleton<ILinuxFeatureSettings>(disabled);
            return disabled;
        }

        var settings = section.Get<LinuxFeatureSettings>() ?? new LinuxFeatureSettings { Enabled = false };
        services.AddSingleton<ILinuxFeatureSettings>(settings);

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux) && settings.Enabled)
        {
            LinuxPathValidator.EnsureSafeLinuxPath(
                settings.KeyPath,
                $"{sectionName}:KeyPath",
                contentRootPath);

            if (string.IsNullOrWhiteSpace(settings.AppName))
            {
                throw new InvalidOperationException(
                    $"'{sectionName}:AppName' must be configured when running on Linux.");
            }

            services.AddDataProtection()
                .PersistKeysToFileSystem(new DirectoryInfo(settings.KeyPath))
                .SetApplicationName(settings.AppName);

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                if (settings.ClearKnownNetworksAndProxies)
                {
                    options.KnownIPNetworks.Clear();
                    options.KnownProxies.Clear();
                }
            });
        }

        return settings;
    }

    public static IApplicationBuilder UseLinuxForwardedHeaders(this IApplicationBuilder app)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            var settings = app.ApplicationServices.GetService<ILinuxFeatureSettings>();
            if (settings?.Enabled == true)
            {
                app.UseForwardedHeaders();
            }
        }

        return app;
    }
}

