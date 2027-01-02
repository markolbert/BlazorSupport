namespace J4JSoftware.BlazorSupport;

public interface IMediaUploadSettings
{
    bool Enabled { get; }
    string StoragePath { get; }
    int MaxFileCount { get; }
    long MaxFileSizeBytes { get; }
    int ThumbnailMaxWidth { get; }
    int ThumbnailMaxHeight { get; }
    int FullImageWebpQuality { get; }
    int ThumbnailWebpQuality { get; }
    bool OfferUploadOptions { get; }

    IReadOnlyList<string> ConvertibleImageTypes { get; }
    IReadOnlyList<string> AllowedPassthroughTypes { get; }
}