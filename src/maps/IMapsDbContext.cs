using Microsoft.EntityFrameworkCore;

namespace J4JSoftware.BlazorSupport;

public interface IMapsDbContext
{
    DbSet<MapEntry> MapEntries { get; }
    DbSet<MapMarker> MapMarkers { get; }
}

