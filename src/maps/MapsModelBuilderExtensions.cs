using Microsoft.EntityFrameworkCore;

namespace J4JSoftware.BlazorSupport;

public static class MapsModelBuilderExtensions
{
    public static ModelBuilder ConfigureMaps(this ModelBuilder builder)
    {
        builder.Entity<MapEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.CenterLat).IsRequired();
            entity.Property(e => e.CenterLng).IsRequired();
            entity.Property(e => e.Zoom).IsRequired();
            entity.Property(e => e.HeightPx).IsRequired();
            entity.Property(e => e.CreatedUtc).IsRequired();

            entity.HasMany(e => e.Markers)
                .WithOne(m => m.MapEntry)
                .HasForeignKey(m => m.MapEntryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MapMarker>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Title).HasMaxLength(200);
            entity.Property(m => m.LinkUrl).HasMaxLength(1000);
            entity.Property(m => m.IconColor).IsRequired().HasMaxLength(32);
            entity.Property(m => m.SortOrder).IsRequired();
        });

        return builder;
    }
}

