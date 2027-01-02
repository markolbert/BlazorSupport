namespace J4JSoftware.BlazorSupport;

public enum MediaCategory
{
    Other = 0,
    Image = 1,
    Video = 2,
    Audio = 3,
    Document = 4
}

public static class MediaCategoryClassifier
{
    private static readonly HashSet<string> DocumentMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "application/rtf",
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.ms-excel",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "application/vnd.ms-powerpoint",
        "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        "application/vnd.oasis.opendocument.text",
        "application/vnd.oasis.opendocument.spreadsheet",
        "application/vnd.oasis.opendocument.presentation"
    };

    private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".wav", ".ogg", ".m4a", ".flac", ".aac", ".weba", ".wma"
    };

    private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".txt", ".csv", ".md", ".rtf",
        ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
        ".odt", ".ods", ".odp"
    };

    public static MediaCategory Classify(string? contentType, string? fileName = null)
    {
        if (!string.IsNullOrWhiteSpace(contentType))
        {
            if (contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                return MediaCategory.Image;

            if (contentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
                return MediaCategory.Video;

            if (contentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
                return MediaCategory.Audio;

            if (contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
                || DocumentMimeTypes.Contains(contentType))
                return MediaCategory.Document;
        }

        if (!string.IsNullOrWhiteSpace(fileName))
        {
            var ext = Path.GetExtension(fileName);
            if (AudioExtensions.Contains(ext))
                return MediaCategory.Audio;

            if (DocumentExtensions.Contains(ext))
                return MediaCategory.Document;
        }

        return MediaCategory.Other;
    }
}

