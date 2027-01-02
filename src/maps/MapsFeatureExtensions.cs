using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorSupport;

public static class MapsFeatureExtensions
{
    private const string NominatimHttpClientName = "J4JBlazorSupport.Maps.Nominatim";
    private static readonly Regex SiteNameTokenRegex = new(@"^[A-Za-z0-9._-]+/[A-Za-z0-9._-]+$", RegexOptions.Compiled);
    private static readonly ConcurrentDictionary<string, (DateTime ExpiresUtc, IReadOnlyList<MapSearchResult> Results)> SearchCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly SemaphoreSlim RateGate = new(1, 1);
    private static DateTime _lastNominatimRequestUtc = DateTime.MinValue;

    public static MapsFeatureSettings AddMapsFeature(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = MapsFeatureSettings.SectionName,
        string siteSettingsSectionName = "SiteSettings")
    {
        var section = configuration.GetSection(sectionName);
        if (!section.Exists())
        {
            var disabled = new MapsFeatureSettings { Enabled = false };
            services.AddSingleton<IMapsFeatureSettings>(disabled);
            return disabled;
        }

        var settings = section.Get<MapsFeatureSettings>() ?? new MapsFeatureSettings { Enabled = false };

        if (settings.Enabled)
        {
            var siteName = configuration[$"{siteSettingsSectionName}:UserAgentSiteName"];
            var userAgent = ValidateAndBuildUserAgent(siteName, settings.Geocoding.ContactEmail);

            settings = settings with
            {
                UserAgentSiteName = siteName!.Trim(),
                GeocodingUserAgent = userAgent
            };

            services.AddHttpClient(NominatimHttpClientName, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(10);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
            });
        }

        services.AddSingleton<IMapsFeatureSettings>(settings);
        return settings;
    }

    public static string ValidateAndBuildUserAgent(string? siteName, string? contactEmail)
    {
        var trimmedSiteName = (siteName ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmedSiteName))
        {
            throw new InvalidOperationException(
                "Maps feature requires 'SiteSettings:UserAgentSiteName' (for example, 'BoilingFrog/1.0').");
        }

        if (!SiteNameTokenRegex.IsMatch(trimmedSiteName))
        {
            throw new InvalidOperationException(
                $"Invalid 'SiteSettings:UserAgentSiteName' value '{trimmedSiteName}'. Expected format 'AppName/Version' (for example, 'BoilingFrog/1.0').");
        }

        var trimmedEmail = (contactEmail ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmedEmail))
        {
            throw new InvalidOperationException(
                "Maps feature requires 'Maps:Geocoding:ContactEmail' to be configured (recommended: store it in User Secrets or an environment variable).");
        }

        if (trimmedEmail.Any(char.IsWhiteSpace)
            || !MailAddress.TryCreate(trimmedEmail, out var mailAddress)
            || !string.Equals(mailAddress.Address, trimmedEmail, StringComparison.Ordinal)
            || !mailAddress.Host.Contains('.', StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Invalid 'Maps:Geocoding:ContactEmail' value '{trimmedEmail}'. Expected a valid email address.");
        }

        var userAgent = $"{trimmedSiteName} ({trimmedEmail})";

        // Confirm System.Net.Http accepts the composed User-Agent header value
        using var validationClient = new HttpClient();
        validationClient.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);

        return userAgent;
    }

    public static IEndpointRouteBuilder MapMapsEndpoints<TDbContext>(
        this IEndpointRouteBuilder endpoints,
        string? routePrefix = null)
        where TDbContext : DbContext, IMapsDbContext
    {
        var prefix = (routePrefix ?? "/maps-api").TrimEnd('/');

        endpoints.MapGet(
            prefix,
            async (
                [FromServices] IDbContextFactory<TDbContext> dbFactory,
                CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
                var list = await db.MapEntries
                    .AsNoTracking()
                    .OrderBy(e => e.Title)
                    .Select(e => new MapSummaryDto(
                        e.Id,
                        e.Title,
                        e.CenterLat,
                        e.CenterLng,
                        e.Zoom,
                        e.HeightPx,
                        e.Markers.Count))
                    .ToListAsync(cancellationToken);

                return Results.Ok(list);
            });

        endpoints.MapGet(
            $"{prefix}/{{id:int}}",
            async (
                int id,
                [FromServices] IDbContextFactory<TDbContext> dbFactory,
                CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
                var map = await db.MapEntries
                    .AsNoTracking()
                    .Include(e => e.Markers)
                    .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

                if (map is null)
                    return Results.NotFound();

                var dto = new MapDto(
                    map.Id,
                    map.Title,
                    map.CenterLat,
                    map.CenterLng,
                    map.Zoom,
                    map.HeightPx,
                    map.Markers
                        .OrderBy(m => m.SortOrder)
                        .ThenBy(m => m.Id)
                        .Select(m => new MapMarkerDto(
                            m.Id,
                            m.Latitude,
                            m.Longitude,
                            m.Title,
                            string.IsNullOrWhiteSpace(m.PopupHtml) ? null : BlogHtmlSanitizer.Sanitize(m.PopupHtml),
                            SanitizeLinkUrl(m.LinkUrl),
                            m.OpenInNewTab,
                            string.IsNullOrWhiteSpace(m.IconColor) ? "#2b6cb0" : m.IconColor))
                        .ToList());

                return Results.Ok(dto);
            });

        endpoints.MapGet(
            $"{prefix}/search",
            async (
                [FromQuery] string? q,
                [FromServices] IHttpClientFactory httpClientFactory,
                [FromServices] IMapsFeatureSettings settings,
                CancellationToken cancellationToken) =>
            {
                var query = (q ?? string.Empty).Trim();
                if (query.Length < 2)
                    return Results.Ok(Array.Empty<MapSearchResult>());

                if (SearchCache.TryGetValue(query, out var cached) && cached.ExpiresUtc > DateTime.UtcNow)
                    return Results.Ok(cached.Results);

                if (!string.Equals(settings.GeocodingProvider, "Nominatim", StringComparison.OrdinalIgnoreCase))
                    return Results.BadRequest(new { error = $"Unsupported geocoding provider: {settings.GeocodingProvider}" });

                await RateGate.WaitAsync(cancellationToken);
                try
                {
                    if (SearchCache.TryGetValue(query, out cached) && cached.ExpiresUtc > DateTime.UtcNow)
                        return Results.Ok(cached.Results);

                    var elapsed = DateTime.UtcNow - _lastNominatimRequestUtc;
                    if (elapsed < TimeSpan.FromSeconds(1))
                    {
                        await Task.Delay(TimeSpan.FromSeconds(1) - elapsed, cancellationToken);
                    }

                    var endpoint = string.IsNullOrWhiteSpace(settings.GeocodingEndpoint)
                        ? "https://nominatim.openstreetmap.org/search"
                        : settings.GeocodingEndpoint.TrimEnd('?');

                    var url = $"{endpoint}?format=jsonv2&limit=6&q={Uri.EscapeDataString(query)}";
                    var client = httpClientFactory.CreateClient(NominatimHttpClientName);

                    using var response = await client.GetAsync(url, cancellationToken);
                    _lastNominatimRequestUtc = DateTime.UtcNow;

                    if (!response.IsSuccessStatusCode)
                        return Results.StatusCode(StatusCodes.Status502BadGateway);

                    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

                    var results = new List<MapSearchResult>();
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in doc.RootElement.EnumerateArray())
                        {
                            var name = item.TryGetProperty("display_name", out var dn) ? dn.GetString() : null;
                            var latStr = item.TryGetProperty("lat", out var latProp) ? latProp.GetString() : null;
                            var lonStr = item.TryGetProperty("lon", out var lonProp) ? lonProp.GetString() : null;

                            if (!string.IsNullOrWhiteSpace(name)
                                && double.TryParse(latStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
                                && double.TryParse(lonStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var lng))
                            {
                                results.Add(new MapSearchResult(name, lat, lng));
                            }
                        }
                    }

                    SearchCache[query] = (DateTime.UtcNow.AddMinutes(30), results);
                    return Results.Ok(results);
                }
                finally
                {
                    RateGate.Release();
                }
            }).RequireAuthorization();

        return endpoints;
    }

    public static string? SanitizeLinkUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        var trimmed = url.Trim();

        // Allow same-origin relative paths
        if (trimmed.StartsWith("/", StringComparison.Ordinal) && !trimmed.StartsWith("//", StringComparison.Ordinal))
            return trimmed;

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeMailto))
        {
            return trimmed;
        }

        return null;
    }
}

