using System.ComponentModel.DataAnnotations;
// ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength

namespace J4JSoftware.BlazorSupport;

public class MediaAsset
{
    public int Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty; // Display only (Razor HTML-encodes it)
    public string StoredFileName { get; set; } = string.Empty;   // e.g., "{Guid:N}.webp"
    public string ContentType { get; set; } = string.Empty;      // e.g., "image/webp", "video/mp4"
    public MediaCategory Category { get; set; } = MediaCategory.Other;
    public long SizeBytes { get; set; }

    [Required, MaxLength(255)]
    public string Keyword { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    public string Description { get; set; } = string.Empty;

    public string? ThumbnailFileName { get; set; }
    public long? ThumbnailSizeBytes { get; set; }

    public int? Width { get; set; }
    public int? Height { get; set; }

    public DateTime UploadedUtc { get; set; } = DateTime.UtcNow; // Store UTC for SQLite consistency
}