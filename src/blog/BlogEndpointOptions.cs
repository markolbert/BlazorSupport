namespace J4JSoftware.BlazorSupport;

public sealed class BlogEndpointOptions
{
    public string RoutePrefix { get; set; } = "/blog-api";

    public bool RequireAuthorizationForGet { get; set; }
    public string? GetAuthorizationPolicy { get; set; }

    public bool RequireAuthorizationForPost { get; set; } = true;
    public string? PostAuthorizationPolicy { get; set; }

    public bool RequireAuthorizationForPut { get; set; } = true;
    public string? PutAuthorizationPolicy { get; set; }

    public bool RequireAuthorizationForDelete { get; set; } = true;
    public string? DeleteAuthorizationPolicy { get; set; }
}

