using Microsoft.EntityFrameworkCore;

namespace J4JSoftware.BlazorSupport;

public interface IMediaAssetDbContext
{
    DbSet<MediaAsset> MediaAssets { get; }
}
