namespace J4JSoftware.BlazorSupport;

public interface IPagerFeatureSettings
{
    int DefaultItemsPerPage { get; }
    bool ShowPageIndicator { get; }
}

public sealed record PagerFeatureSettings : IPagerFeatureSettings
{
    public const string SectionName = "Pager";

    public int DefaultItemsPerPage { get; init; } = 5;
    public bool ShowPageIndicator { get; init; } = true;
}

