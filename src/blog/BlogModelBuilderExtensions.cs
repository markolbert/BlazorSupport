using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace J4JSoftware.BlazorSupport;

public static class BlogModelBuilderExtensions
{
    public static ModelBuilder ConfigureBlogEntries<TUser, TUserKey>(
        this ModelBuilder builder,
        DeleteBehavior deleteBehavior = DeleteBehavior.Restrict)
        where TUser : IdentityUser<TUserKey>
        where TUserKey : IEquatable<TUserKey>
    {
        builder.Entity<BlogEntry<TUserKey>>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.AuthorId).IsRequired();
            entity.Property(e => e.CreatedUtc).IsRequired();
            entity.Property(e => e.Category).HasMaxLength(255);
            entity.Property(e => e.Title).HasMaxLength(500);
            entity.Property(e => e.Tags).HasMaxLength(255);
            entity.Property(e => e.Content).IsRequired();

            entity.HasIndex(e => e.AuthorId);
            entity.HasIndex(e => e.CreatedUtc);
            entity.HasIndex(e => e.LastEditedUtc);
            entity.HasIndex(e => e.ImageId);

            entity.HasOne<TUser>()
                  .WithMany()
                  .HasForeignKey(e => e.AuthorId)
                  .OnDelete(deleteBehavior);
        });

        return builder;
    }
}

