using Microsoft.EntityFrameworkCore;

namespace J4JSoftware.BlazorSupport;

public static class GlossaryModelBuilderExtensions
{
    public static ModelBuilder ConfigureGlossaryEntries(this ModelBuilder builder)
    {
        builder.Entity<GlossaryEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Phrase).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Aliases).HasMaxLength(500);
            entity.Property(e => e.Description).IsRequired();
            entity.Property(e => e.CreatedUtc).IsRequired();

            entity.HasIndex(e => e.Phrase).IsUnique();
        });

        return builder;
    }
}

