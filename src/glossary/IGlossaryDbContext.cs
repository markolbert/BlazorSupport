using Microsoft.EntityFrameworkCore;

namespace J4JSoftware.BlazorSupport;

public interface IGlossaryDbContext
{
    DbSet<GlossaryEntry> GlossaryEntries { get; }
}

