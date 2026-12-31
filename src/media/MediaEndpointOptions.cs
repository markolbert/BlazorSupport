namespace J4JSoftware.BlazorSupport;

public sealed class MediaEndpointOptions
{
    public string RoutePrefix { get; set; } = "/media";

    public bool RequireAuthorizationForGet { get; set; }
    public string? GetAuthorizationPolicy { get; set; }

    public bool RequireAuthorizationForPost { get; set; } = true;
    public string? PostAuthorizationPolicy { get; set; }

    public bool RequireAuthorizationForDelete { get; set; } = true;
    public string? DeleteAuthorizationPolicy { get; set; }

    public TimeSpan CacheMaxAge { get; set; } = TimeSpan.FromDays(365);
    public bool ImmutableCache { get; set; } = true;
}