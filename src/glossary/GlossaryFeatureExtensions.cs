using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorSupport;

public static class GlossaryFeatureExtensions
{
    public static GlossaryFeatureSettings AddGlossaryFeature(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = GlossaryFeatureSettings.SectionName)
    {
        var section = configuration.GetSection(sectionName);
        if (!section.Exists())
        {
            var disabled = new GlossaryFeatureSettings { Enabled = false };
            services.AddSingleton<IGlossaryFeatureSettings>(disabled);
            return disabled;
        }

        var settings = section.Get<GlossaryFeatureSettings>() ?? new GlossaryFeatureSettings { Enabled = false };
        services.AddSingleton<IGlossaryFeatureSettings>(settings);
        return settings;
    }

    public static IEndpointRouteBuilder MapGlossaryEndpoints<TDbContext>(
        this IEndpointRouteBuilder endpoints,
        string? routePrefix = null)
        where TDbContext : DbContext, IGlossaryDbContext
    {
        var prefix = (routePrefix ?? "/glossary-api").TrimEnd('/');

        endpoints.MapGet(
            $"{prefix}/{{id:int}}",
            async (
                int id,
                [FromServices] IDbContextFactory<TDbContext> dbFactory,
                CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
                var entry = await db.GlossaryEntries
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

                if (entry is null)
                    return Results.NotFound();

                return Results.Ok(new GlossaryPopupItem(
                    entry.Id,
                    entry.Phrase,
                    BlogHtmlSanitizer.Sanitize(entry.Description)));
            });

        return endpoints;
    }
}

