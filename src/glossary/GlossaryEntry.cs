using System.ComponentModel.DataAnnotations;

namespace J4JSoftware.BlazorSupport;

public class GlossaryEntry
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Phrase { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Aliases { get; set; }

    [Required]
    public string Description { get; set; } = string.Empty;

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public DateTime? LastEditedUtc { get; set; }
}

