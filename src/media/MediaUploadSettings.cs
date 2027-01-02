namespace J4JSoftware.BlazorSupport;

public sealed record MediaUploadSettings : IMediaUploadSettings
{
    public const string SectionName = "MediaUpload";

    public bool Enabled { get; init; } = true;
    public string StoragePath { get; init; } = "media";
    public int MaxFileCount { get; init; } = 10;
    public long MaxFileSizeBytes { get; init; } = 104_857_600;
    public int ThumbnailMaxWidth { get; init; } = 400;
    public int ThumbnailMaxHeight { get; init; } = 400;
    public int FullImageWebpQuality { get; init; } = 82;
    public int ThumbnailWebpQuality { get; init; } = 75;
    public bool OfferUploadOptions { get; init; }

    public IReadOnlyList<string> ConvertibleImageTypes { get; init; } =
    [
        "image/jpeg",
        "image/png",
        "image/bmp",
        "image/tiff"
    ];

    public IReadOnlyList<string> AllowedPassthroughTypes { get; init; } =
    [
        "image/webp",
        "image/gif",
        "video/mp4",
        "video/webm",
        "audio/mpeg",
        "audio/wav",
        "audio/x-wav",
        "audio/ogg",
        "audio/mp4",
        "audio/flac",
        "audio/aac",
        "audio/webm",
        "application/pdf",
        "text/plain",
        "text/csv",
        "text/markdown",
        "application/rtf",
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.ms-excel",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "application/vnd.ms-powerpoint",
        "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        "application/vnd.oasis.opendocument.text",
        "application/vnd.oasis.opendocument.spreadsheet"
    ];
}

