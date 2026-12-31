using Microsoft.EntityFrameworkCore;

namespace J4JSoftware.BlazorSupport;

public interface IBlogDbContext<TUserKey>
    where TUserKey : IEquatable<TUserKey>
{
    DbSet<BlogEntry<TUserKey>> BlogEntries { get; }
}

