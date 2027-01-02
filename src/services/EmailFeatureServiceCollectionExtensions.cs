using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorSupport.Services;

public static class EmailFeatureServiceCollectionExtensions
{
    public static EmailFeatureSettings AddEmailFeature(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = EmailFeatureSettings.SectionName)
    {
        var section = configuration.GetSection(sectionName);
        if (!section.Exists())
        {
            var disabled = new EmailFeatureSettings { Enabled = false };
            services.AddSingleton<IEmailFeatureSettings>(disabled);
            return disabled;
        }

        var settings = section.Get<EmailFeatureSettings>() ?? new EmailFeatureSettings { Enabled = false };

        if (settings.Enabled && settings.Provider != EmailProvider.None)
        {
            if (settings.MaxEmailsPerMinute < 1)
            {
                throw new InvalidOperationException(
                    $"Configuration section '{sectionName}:MaxEmailsPerMinute' must be at least 1.");
            }

            switch (settings.Provider)
            {
                case EmailProvider.Imap:
                    if (settings.Imap?.IsConfigured != true)
                    {
                        throw new InvalidOperationException(
                            $"Configuration section '{sectionName}' specifies Provider 'Imap', " +
                            $"but '{sectionName}:Imap:Host' and '{sectionName}:Imap:Password' must be configured.");
                    }
                    services.AddScoped<IEmailService, ImapEmailService>();
                    break;

                case EmailProvider.Exchange:
                    if (settings.Exchange?.IsConfigured != true)
                    {
                        throw new InvalidOperationException(
                            $"Configuration section '{sectionName}' specifies Provider 'Exchange', " +
                            $"but '{sectionName}:Exchange:TenantId', 'ClientId', and 'ClientSecret' must be configured.");
                    }
                    services.AddScoped<IEmailService, ExchangeEmailService>();
                    break;
            }

            services.AddSingleton<IEmailBroadcastQueue, EmailBroadcastQueue>();
            services.AddHostedService<EmailBroadcastWorker>();
        }

        services.AddSingleton<IEmailFeatureSettings>(settings);
        return settings;
    }
}

