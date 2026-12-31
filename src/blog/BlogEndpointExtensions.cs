using System.ComponentModel;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace J4JSoftware.BlazorSupport;

public sealed record BlogEntryWriteRequest(
    string? Category,
    string? Title,
    string? Tags,
    string Content,
    int? ImageId = null,
    int? ImageWidth = null,
    int? ImageHeight = null);

public static class BlogEndpointExtensions
{
    public static IEndpointRouteBuilder MapBlogEndpoints<TDbContext, TUserKey>(
        this IEndpointRouteBuilder endpoints,
        Action<BlogEndpointOptions>? configure = null)
        where TDbContext : DbContext, IBlogDbContext<TUserKey>
        where TUserKey : IEquatable<TUserKey>
    {
        var options = new BlogEndpointOptions();
        configure?.Invoke(options);

        var prefix = options.RoutePrefix.TrimEnd('/');

        var getEndpoint = endpoints.MapGet(
            $"{prefix}/{{id:int}}",
            async (
                int id,
                [FromServices] IDbContextFactory<TDbContext> dbFactory,
                CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
                var entry = await db.BlogEntries
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

                return entry is null ? Results.NotFound() : Results.Ok(entry);
            });

        ApplyAuthorization(getEndpoint, options.RequireAuthorizationForGet, options.GetAuthorizationPolicy);

        var postEndpoint = endpoints.MapPost(
            prefix,
            async (
                [FromBody] BlogEntryWriteRequest request,
                ClaimsPrincipal user,
                [FromServices] IDbContextFactory<TDbContext> dbFactory,
                CancellationToken cancellationToken) =>
            {
                var validationError = ValidateWriteRequest(request);
                if (validationError is not null)
                {
                    return Results.BadRequest(new { error = validationError });
                }

                var rawUserId = user.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!TryParseUserKey<TUserKey>(rawUserId, out var authorId))
                {
                    return Results.Unauthorized();
                }

                var sanitizedContent = BlogHtmlSanitizer.Sanitize(request.Content);
                if (string.IsNullOrWhiteSpace(BlogHtmlSanitizer.ToPlainText(sanitizedContent))
                    && !sanitizedContent.Contains("<img", StringComparison.OrdinalIgnoreCase))
                {
                    return Results.BadRequest(new { error = "Content is required." });
                }

                var entity = new BlogEntry<TUserKey>
                {
                    AuthorId = authorId,
                    CreatedUtc = DateTime.UtcNow,
                    Category = NormalizeOptional(request.Category),
                    Title = NormalizeOptional(request.Title),
                    Tags = NormalizeOptional(request.Tags),
                    Content = sanitizedContent,
                    ImageId = request.ImageId,
                    ImageWidth = request.ImageWidth is > 0 ? request.ImageWidth : null,
                    ImageHeight = request.ImageHeight is > 0 ? request.ImageHeight : null
                };

                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
                db.BlogEntries.Add(entity);
                await db.SaveChangesAsync(cancellationToken);

                return Results.Created($"{prefix}/{entity.Id}", entity);
            });

        ApplyAuthorization(postEndpoint, options.RequireAuthorizationForPost, options.PostAuthorizationPolicy);

        var putEndpoint = endpoints.MapPut(
            $"{prefix}/{{id:int}}",
            async (
                int id,
                [FromBody] BlogEntryWriteRequest request,
                [FromServices] IDbContextFactory<TDbContext> dbFactory,
                CancellationToken cancellationToken) =>
            {
                var validationError = ValidateWriteRequest(request);
                if (validationError is not null)
                {
                    return Results.BadRequest(new { error = validationError });
                }

                var sanitizedContent = BlogHtmlSanitizer.Sanitize(request.Content);
                if (string.IsNullOrWhiteSpace(BlogHtmlSanitizer.ToPlainText(sanitizedContent))
                    && !sanitizedContent.Contains("<img", StringComparison.OrdinalIgnoreCase))
                {
                    return Results.BadRequest(new { error = "Content is required." });
                }

                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
                var entity = await db.BlogEntries.FindAsync([id], cancellationToken);
                if (entity is null)
                {
                    return Results.NotFound();
                }

                entity.Category = NormalizeOptional(request.Category);
                entity.Title = NormalizeOptional(request.Title);
                entity.Tags = NormalizeOptional(request.Tags);
                entity.Content = sanitizedContent;
                entity.ImageId = request.ImageId;
                entity.ImageWidth = request.ImageWidth is > 0 ? request.ImageWidth : null;
                entity.ImageHeight = request.ImageHeight is > 0 ? request.ImageHeight : null;
                entity.LastEditedUtc = DateTime.UtcNow;

                await db.SaveChangesAsync(cancellationToken);

                return Results.Ok(entity);
            });

        ApplyAuthorization(putEndpoint, options.RequireAuthorizationForPut, options.PutAuthorizationPolicy);

        var deleteEndpoint = endpoints.MapDelete(
            $"{prefix}/{{id:int}}",
            async (
                int id,
                [FromServices] IDbContextFactory<TDbContext> dbFactory,
                CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
                var entity = await db.BlogEntries.FindAsync([id], cancellationToken);
                if (entity is null)
                {
                    return Results.NotFound();
                }

                db.BlogEntries.Remove(entity);
                await db.SaveChangesAsync(cancellationToken);

                return Results.NoContent();
            });

        ApplyAuthorization(deleteEndpoint, options.RequireAuthorizationForDelete, options.DeleteAuthorizationPolicy);

        return endpoints;
    }

    private static void ApplyAuthorization(
        RouteHandlerBuilder endpoint,
        bool requireAuthorization,
        string? policy)
    {
        if (!string.IsNullOrWhiteSpace(policy))
        {
            endpoint.RequireAuthorization(policy);
        }
        else if (requireAuthorization)
        {
            endpoint.RequireAuthorization();
        }
    }

    private static string? ValidateWriteRequest(BlogEntryWriteRequest request)
    {
        if (!string.IsNullOrEmpty(request.Category) && request.Category.Length > 255)
            return "Category cannot exceed 255 characters.";

        if (!string.IsNullOrEmpty(request.Title) && request.Title.Length > 500)
            return "Title cannot exceed 500 characters.";

        if (!string.IsNullOrEmpty(request.Tags) && request.Tags.Length > 255)
            return "Tags cannot exceed 255 characters.";

        if (string.IsNullOrWhiteSpace(request.Content))
            return "Content is required.";

        return null;
    }

    private static string? NormalizeOptional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    internal static bool TryParseUserKey<TUserKey>(string? raw, out TUserKey key)
        where TUserKey : IEquatable<TUserKey>
    {
        key = default!;
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        if (typeof(TUserKey) == typeof(string))
        {
            key = (TUserKey)(object)raw;
            return true;
        }

        if (typeof(TUserKey) == typeof(Guid) && Guid.TryParse(raw, out var guid))
        {
            key = (TUserKey)(object)guid;
            return true;
        }

        var converter = TypeDescriptor.GetConverter(typeof(TUserKey));
        if (converter.CanConvertFrom(typeof(string)))
        {
            try
            {
                var converted = converter.ConvertFromInvariantString(raw);
                if (converted is TUserKey typed)
                {
                    key = typed;
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        return false;
    }
}

