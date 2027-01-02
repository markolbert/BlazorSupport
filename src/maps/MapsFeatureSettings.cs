namespace J4JSoftware.BlazorSupport;

public interface IMapsFeatureSettings
{
    bool Enabled { get; }
    string ApiRoutePrefix { get; }
    string TileUrl { get; }
    string TileAttribution { get; }
    string GeocodingProvider { get; }
    string GeocodingUserAgent { get; }
    string GeocodingEndpoint { get; }
    string? GeocodingContactEmail { get; }
    string? UserAgentSiteName { get; }
}

public sealed record MapsGeocodingSettings
{
    public string Provider { get; init; } = "Nominatim";
    public string? ContactEmail { get; init; }
    public string Endpoint { get; init; } = "https://nominatim.openstreetmap.org/search";
}

public sealed record MapsFeatureSettings : IMapsFeatureSettings
{
    public const string SectionName = "Maps";

    public bool Enabled { get; init; } = true;
    public string ApiRoutePrefix { get; init; } = "/maps-api";
    public string TileUrl { get; init; } = "https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png";
    public string TileAttribution { get; init; } = "&copy; <a href=\"https://www.openstreetmap.org/copyright\" target=\"_blank\" rel=\"noopener noreferrer\">OpenStreetMap</a> contributors";
    public MapsGeocodingSettings Geocoding { get; init; } = new();

    public string? UserAgentSiteName { get; init; }
    public string GeocodingUserAgent { get; init; } = string.Empty;

    string IMapsFeatureSettings.GeocodingProvider => Geocoding.Provider;
    string IMapsFeatureSettings.GeocodingUserAgent => GeocodingUserAgent;
    string IMapsFeatureSettings.GeocodingEndpoint => Geocoding.Endpoint;
    string? IMapsFeatureSettings.GeocodingContactEmail => Geocoding.ContactEmail;
}

