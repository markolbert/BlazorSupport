namespace J4JSoftware.BlazorSupport;

using Microsoft.EntityFrameworkCore;

using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

public sealed record MediaUploadResult(bool Success, string Message, MediaAsset? Asset = null);

public sealed record MediaCropRequest(int X, int Y, int Width, int Height);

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
            int? width = null;
            int? height = null;

            if (generateThumbnail)
            {
                using var ms = new MemoryStream();
                await inputStream.CopyToAsync(ms, cancellationToken);
                ms.Position = 0;

                using var image = await Image.LoadAsync(ms, cancellationToken);
                width = image.Width;
                height = image.Height;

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
                Category = MediaCategoryClassifier.Classify(contentType, originalFileName),
                SizeBytes = savedSizeBytes,
                ThumbnailFileName = thumbName,
                ThumbnailSizeBytes = thumbSizeBytes,
                Width = width,
                Height = height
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

    public static async Task<MediaUploadResult> CropAsync<TDbContext>(
        int sourceMediaId,
        MediaCropRequest request,
        IMediaUploadSettings settings,
        TDbContext db,
        CancellationToken cancellationToken = default)
        where TDbContext : DbContext, IMediaAssetDbContext
    {
        var source = await db.MediaAssets.FindAsync([sourceMediaId], cancellationToken);
        if (source is null)
        {
            return new MediaUploadResult(false, "Source media asset not found.");
        }

        if (source.Category != MediaCategory.Image
            || !source.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return new MediaUploadResult(false, "Only image assets can be cropped.");
        }

        var sourcePath = Path.GetFullPath(Path.Combine(settings.StoragePath, source.StoredFileName));
        if (!File.Exists(sourcePath))
        {
            return new MediaUploadResult(false, "Source image file not found on disk.");
        }

        Directory.CreateDirectory(settings.StoragePath);

        var baseId = Guid.NewGuid().ToString("N");
        var storedName = $"{baseId}.webp";
        var fullPath = Path.Combine(settings.StoragePath, storedName);
        var thumbName = $"{baseId}_thumb.webp";
        var thumbPath = Path.Combine(settings.StoragePath, thumbName);

        try
        {
            using var image = await Image.LoadAsync(sourcePath, cancellationToken);

            var cx = Math.Clamp(request.X, 0, Math.Max(0, image.Width - 1));
            var cy = Math.Clamp(request.Y, 0, Math.Max(0, image.Height - 1));
            var cw = Math.Clamp(request.Width, 1, image.Width - cx);
            var ch = Math.Clamp(request.Height, 1, image.Height - cy);

            using var cropped = image.Clone(ctx => ctx.Crop(new Rectangle(cx, cy, cw, ch)));

            var resolvedFullQuality = Math.Clamp(
                settings.FullImageWebpQuality,
                MinWebpQuality,
                MaxWebpQuality);

            var fullEncoder = new WebpEncoder
            {
                Quality = resolvedFullQuality,
                FileFormat = WebpFileFormatType.Lossy
            };

            await using (var fs = new FileStream(fullPath, FileMode.Create))
            {
                await cropped.SaveAsWebpAsync(fs, fullEncoder, cancellationToken);
            }

            var savedSizeBytes = new FileInfo(fullPath).Length;

            using var thumb = cropped.Clone(ctx => ctx.Resize(new ResizeOptions
            {
                Size = new Size(settings.ThumbnailMaxWidth, settings.ThumbnailMaxHeight),
                Mode = ResizeMode.Max
            }));

            var resolvedThumbQuality = Math.Clamp(
                settings.ThumbnailWebpQuality,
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

            var thumbSizeBytes = new FileInfo(thumbPath).Length;

            var nameWithoutExt = Path.GetFileNameWithoutExtension(source.OriginalFileName);
            var entity = new MediaAsset
            {
                OriginalFileName = $"{nameWithoutExt}_cropped.webp",
                StoredFileName = storedName,
                ContentType = "image/webp",
                Category = MediaCategory.Image,
                SizeBytes = savedSizeBytes,
                Keyword = source.Keyword,
                Description = source.Description,
                ThumbnailFileName = thumbName,
                ThumbnailSizeBytes = thumbSizeBytes,
                Width = cropped.Width,
                Height = cropped.Height
            };

            db.MediaAssets.Add(entity);
            await db.SaveChangesAsync(cancellationToken);

            return new MediaUploadResult(true, $"Cropped {entity.OriginalFileName} ({savedSizeBytes / 1024} KB)", entity);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            DeleteIfExists(fullPath);
            DeleteIfExists(thumbPath);
            return new MediaUploadResult(false, "Crop canceled.");
        }
        catch (UnknownImageFormatException)
        {
            DeleteIfExists(fullPath);
            DeleteIfExists(thumbPath);
            return new MediaUploadResult(false, "Source file is not a valid image.");
        }
        catch (Exception ex)
        {
            DeleteIfExists(fullPath);
            DeleteIfExists(thumbPath);
            return new MediaUploadResult(false, $"Crop failed: {ex.Message}");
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