using System.ComponentModel.DataAnnotations;

namespace J4JSoftware.BlazorSupport;

public class BlogEntry<TUserKey>
    where TUserKey : IEquatable<TUserKey>
{
    public int Id { get; set; }

    [Required]
    public TUserKey AuthorId { get; set; } = default!;

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public DateTime? LastEditedUtc { get; set; }

    [MaxLength(255)]
    public string? Category { get; set; }

    [MaxLength(500)]
    public string? Title { get; set; }

    [MaxLength(255)]
    public string? Tags { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    public int? ImageId { get; set; }

    public int? ImageWidth { get; set; }

    public int? ImageHeight { get; set; }
}

