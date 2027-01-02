namespace J4JSoftware.BlazorSupport;

public sealed record BlogFeatureSettings : IBlogFeatureSettings
{
    public const string SectionName = "Blog";

    public bool Enabled { get; init; } = true;
    public string ApiRoutePrefix { get; init; } = "/blog-api";
    public int ItemsPerPage { get; init; } = 5;
    public int ContentPreviewLength { get; init; } = 300;
}

