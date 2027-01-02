namespace J4JSoftware.BlazorSupport;

public interface IBlogFeatureSettings
{
    bool Enabled { get; }
    string ApiRoutePrefix { get; }
    int ItemsPerPage { get; }
    int ContentPreviewLength { get; }
}
