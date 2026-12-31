namespace J4JSoftware.BlazorSupport;

using Microsoft.EntityFrameworkCore;

using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

public sealed record MediaUploadResult(bool Success, string Message, MediaAsset? Asset = null);

public static class MediaUploadProcessor
{
    public const int MinWebpQuality = 20;
    public const int MaxWebpQuality = 100;

    public static async Task<MediaUploadResult> ProcessAsync<TDbContext>(
        Stream inputStream,
        string originalFileName,
        string rawContentType,
        IMediaUploadSettings settings,
        TDbContext db,
        bool convertGifToWebp = false,
        int? fullImageWebpQuality = null,
        int? thumbnailWebpQuality = null,
        CancellationToken cancellationToken = default)
        where TDbContext : DbContext, IMediaAssetDbContext
    {
        var isInConvertibleList = settings.ConvertibleImageTypes
            .Contains(rawContentType, StringComparer.OrdinalIgnoreCase);

        var isAllowedPassthrough = settings.AllowedPassthroughTypes
            .Contains(rawContentType, StringComparer.OrdinalIgnoreCase);

        if (!isInConvertibleList && !isAllowedPassthrough)
        {
            return new MediaUploadResult(false, $"{originalFileName}: file type '{rawContentType}' is not allowed.");
        }

        Directory.CreateDirectory(settings.StoragePath);

        var isGif = string.Equals(rawContentType, "image/gif", StringComparison.OrdinalIgnoreCase);
        var isConvertible = isInConvertibleList || (isGif && convertGifToWebp);
        var isAlreadyWebp = string.Equals(rawContentType, "image/webp", StringComparison.OrdinalIgnoreCase);
        var generateThumbnail = isConvertible || isAlreadyWebp;

        var baseId = Guid.NewGuid().ToString("N");
        var ext = isConvertible ? ".webp" : Path.GetExtension(originalFileName);
        var contentType = isConvertible ? "image/webp" : rawContentType;

        var storedName = $"{baseId}{ext}";
        var fullPath = Path.Combine(settings.StoragePath, storedName);

        string? thumbName = null;
        string? thumbPath = null;

        try
        {
            long savedSizeBytes;
            long? thumbSizeBytes = null;

            if (generateThumbnail)
            {
                using var ms = new MemoryStream();
                await inputStream.CopyToAsync(ms, cancellationToken);
                ms.Position = 0;

                using var image = await Image.LoadAsync(ms, cancellationToken);

                var resolvedFullQuality = Math.Clamp(
                    fullImageWebpQuality ?? settings.FullImageWebpQuality,
                    MinWebpQuality,
                    MaxWebpQuality);

                var fullEncoder = new WebpEncoder
                {
                    Quality = resolvedFullQuality,
                    FileFormat = WebpFileFormatType.Lossy
                };

                await using (var fs = new FileStream(fullPath, FileMode.Create))
                {
                    if (isConvertible)
                    {
                        await image.SaveAsWebpAsync(fs, fullEncoder, cancellationToken);
                    }
                    else
                    {
                        ms.Position = 0;
                        await ms.CopyToAsync(fs, cancellationToken);
                    }
                }

                savedSizeBytes = new FileInfo(fullPath).Length;

                thumbName = $"{baseId}_thumb.webp";
                thumbPath = Path.Combine(settings.StoragePath, thumbName);

                using var thumb = image.Clone(ctx => ctx.Resize(new ResizeOptions
                {
                    Size = new Size(settings.ThumbnailMaxWidth, settings.ThumbnailMaxHeight),
                    Mode = ResizeMode.Max
                }));

                var resolvedThumbQuality = Math.Clamp(
                    thumbnailWebpQuality ?? settings.ThumbnailWebpQuality,
                    MinWebpQuality,
                    MaxWebpQuality);

                var thumbEncoder = new WebpEncoder
                {
                    Quality = resolvedThumbQuality,
                    FileFormat = WebpFileFormatType.Lossy
                };

                await using (var tfs = new FileStream(thumbPath, FileMode.Create))
                {
                    await thumb.SaveAsWebpAsync(tfs, thumbEncoder, cancellationToken);
                }

                thumbSizeBytes = new FileInfo(thumbPath).Length;
            }
            else
            {
                await using (var fs = new FileStream(fullPath, FileMode.Create))
                {
                    await inputStream.CopyToAsync(fs, cancellationToken);
                }

                savedSizeBytes = new FileInfo(fullPath).Length;
            }

            var entity = new MediaAsset
            {
                OriginalFileName = originalFileName,
                StoredFileName = storedName,
                ContentType = contentType,
                SizeBytes = savedSizeBytes,
                ThumbnailFileName = thumbName,
                ThumbnailSizeBytes = thumbSizeBytes
            };

            db.MediaAssets.Add(entity);
            await db.SaveChangesAsync(cancellationToken);

            var summary = thumbSizeBytes.HasValue
                ? $"{originalFileName} → WebP ({savedSizeBytes / 1024} KB) + thumb ({thumbSizeBytes.Value / 1024} KB)"
                : $"{originalFileName} ({savedSizeBytes / 1024} KB)";

            return new MediaUploadResult(true, summary, entity);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            DeleteIfExists(fullPath);
            DeleteIfExists(thumbPath);
            return new MediaUploadResult(false, $"{originalFileName}: upload canceled.");
        }
        catch (UnknownImageFormatException)
        {
            DeleteIfExists(fullPath);
            DeleteIfExists(thumbPath);
            return new MediaUploadResult(false, $"{originalFileName}: not a valid image file.");
        }
        catch (IOException ex)
        {
            DeleteIfExists(fullPath);
            DeleteIfExists(thumbPath);
            return new MediaUploadResult(false, $"{originalFileName}: {ex.Message}");
        }
        catch (Exception ex)
        {
            DeleteIfExists(fullPath);
            DeleteIfExists(thumbPath);
            return new MediaUploadResult(false, $"{originalFileName}: unexpected error ({ex.Message}).");
        }
    }

    private static void DeleteIfExists(string? path)
    {
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            File.Delete(path);
        }
    }
}