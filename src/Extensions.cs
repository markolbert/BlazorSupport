#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// Extensions.cs
//
// This file is part of JumpForJoy Software's BlazorSupport package.
// 
// BlazorSupport is free software: you can redistribute it and/or modify it 
// under the terms of the GNU General Public License as published by the 
// Free Software Foundation, either version 3 of the License, or 
// (at your option) any later version.
// 
// BlazorSupport is distributed in the hope that it will be useful, but 
// WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY 
// or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License 
// for more details.
// 
// You should have received a copy of the GNU General Public License along 
// with BlazorSupport. If not, see <https://www.gnu.org/licenses/>.
#endregion

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;

namespace J4JSoftware.BlazorSupport;

public static class Extensions
{
    public static string DigitsOnly( string? value ) => new( ( value ?? "" ).Where( char.IsAsciiDigit ).ToArray() );

    public static string FormatPhone( string? value )
    {
        var digits = DigitsOnly( value );

        return digits.Length == 10
            ? $"({digits[ ..3 ]}) {digits[ 3..6 ]}-{digits[ 6.. ]}"
            : digits;
    }

    public static IEndpointRouteBuilder MapMediaEndpoints<TDbContext>(
        this IEndpointRouteBuilder endpoints,
        Action<MediaEndpointOptions>? configure = null
    )
    where TDbContext : DbContext, IMediaAssetDbContext
    {
        var options = new MediaEndpointOptions();
        configure?.Invoke( options );

        var isGetAuthorized = !string.IsNullOrWhiteSpace( options.GetAuthorizationPolicy )
                              || options.RequireAuthorizationForGet;

        var cacheControlValue = BuildCacheControlHeader( isGetAuthorized, options );

        var getEndpoint = endpoints.MapGet( $"{options.RoutePrefix}/{{id:int}}",
                                            async
                                            (
                                                int id, HttpContext httpContext,
                                                [FromServices] IDbContextFactory<TDbContext> dbFactory,
                                                [FromServices] IMediaUploadSettings settings,
                                                bool thumb = false
                                            ) =>
                                            {
                                                await using var db =
                                                    await dbFactory
                                                       .CreateDbContextAsync();
                                                var asset =
                                                    await db.MediaAssets.FindAsync( id );
                                                if( asset is null )
                                                    return Results.NotFound();

                                                var useThumb = thumb
                                                    && !string
                                                       .IsNullOrEmpty( asset
                                                           .ThumbnailFileName );
                                                var fileName = useThumb
                                                    ? asset.ThumbnailFileName!
                                                    : asset.StoredFileName;
                                                var contentType = useThumb
                                                    ? "image/webp"
                                                    : asset.ContentType;

                                                var fullPath =
                                                    Path.GetFullPath(
                                                        Path.Combine( settings.StoragePath,
                                                            fileName ) );
                                                if( !File.Exists( fullPath ) )
                                                    return Results.NotFound();

                                                // Only attach Cache-Control on successful responses (not 404s)
                                                if( cacheControlValue is not null )
                                                    httpContext.Response.Headers
                                                            [ HeaderNames.CacheControl ] =
                                                        cacheControlValue;

                                                return Results.File( fullPath,
                                                    contentType,
                                                    enableRangeProcessing: true );
                                            } );

        if( !string.IsNullOrWhiteSpace( options.GetAuthorizationPolicy ) )
        {
            getEndpoint.RequireAuthorization( options.GetAuthorizationPolicy );
        }
        else if( options.RequireAuthorizationForGet )
        {
            getEndpoint.RequireAuthorization();
        }

        var deleteEndpoint = endpoints.MapDelete( $"{options.RoutePrefix}/{{id:int}}",
                                                  async
                                                  (
                                                      int id,
                                                      [FromServices] IDbContextFactory<TDbContext>
                                                          dbFactory,
                                                      [FromServices] IMediaUploadSettings settings,
                                                      [FromServices] ILoggerFactory loggerFactory,
                                                      CancellationToken cancellationToken
                                                  ) =>
                                                  {
                                                      var logger =
                                                          loggerFactory
                                                             .CreateLogger( "MediaEndpoints" );
                                                      var deleted =
                                                          await DeleteMediaAssetAsync( id,
                                                              dbFactory,
                                                              settings,
                                                              logger,
                                                              cancellationToken );

                                                      return deleted
                                                          ? Results.NoContent()
                                                          : Results.NotFound();
                                                  } );

        if( !string.IsNullOrWhiteSpace( options.DeleteAuthorizationPolicy ) )
        {
            deleteEndpoint.RequireAuthorization( options.DeleteAuthorizationPolicy );
        }
        else if( options.RequireAuthorizationForDelete )
        {
            deleteEndpoint.RequireAuthorization();
        }

        var postEndpoint = endpoints.MapPost( options.RoutePrefix,
                                              async
                                              (
                                                  IFormFileCollection files,
                                                  [FromServices] IDbContextFactory<TDbContext> dbFactory,
                                                  [FromServices] IMediaUploadSettings settings,
                                                  bool convertGifToWebp = false,
                                                  int? fullImageWebpQuality = null,
                                                  int? thumbnailWebpQuality = null,
                                                  CancellationToken cancellationToken = default
                                              ) =>
                                              {
                                                  if( files.Count == 0 )
                                                  {
                                                      return Results.BadRequest( new
                                                      {
                                                          error =
                                                              "No files were uploaded."
                                                      } );
                                                  }

                                                  if( files.Count
                                                      > settings.MaxFileCount )
                                                  {
                                                      return Results.BadRequest( new
                                                      {
                                                          error =
                                                              $"Maximum of {settings.MaxFileCount} files allowed per request."
                                                      } );
                                                  }

                                                  await using var db =
                                                      await dbFactory
                                                         .CreateDbContextAsync( cancellationToken );
                                                  var results =
                                                      new List<MediaUploadResult>( files
                                                         .Count );

                                                  foreach( var file in files )
                                                  {
                                                      if( cancellationToken.IsCancellationRequested )
                                                      {
                                                          break;
                                                      }

                                                      if( file.Length == 0 )
                                                      {
                                                          results
                                                             .Add( new
                                                                  MediaUploadResult( false,
                                                                      $"{file.FileName}: file is empty." ) );
                                                          continue;
                                                      }

                                                      if( file.Length
                                                          > settings.MaxFileSizeBytes )
                                                      {
                                                          results
                                                             .Add( new
                                                                  MediaUploadResult( false,
                                                                      $"{file.FileName}: exceeds max size of {settings.MaxFileSizeBytes / ( 1024 * 1024 )} MB." ) );
                                                          continue;
                                                      }

                                                      await using var stream =
                                                          file.OpenReadStream();
                                                      var result =
                                                          await MediaUploadProcessor
                                                             .ProcessAsync( stream,
                                                                  file.FileName,
                                                                  file.ContentType,
                                                                  settings,
                                                                  db,
                                                                  convertGifToWebp,
                                                                  fullImageWebpQuality,
                                                                  thumbnailWebpQuality,
                                                                  cancellationToken );

                                                      results.Add( result );
                                                  }

                                                  var uploaded = results
                                                     .Where( r => r is { Success: true, Asset: not null } )
                                                     .Select( r => r.Asset! )
                                                     .ToList();
                                                  return Results.Ok( new
                                                  {
                                                      uploaded, results
                                                  } );
                                              } );

        if( !string.IsNullOrWhiteSpace( options.PostAuthorizationPolicy ) )
        {
            postEndpoint.RequireAuthorization( options.PostAuthorizationPolicy );
        }
        else if( options.RequireAuthorizationForPost )
        {
            postEndpoint.RequireAuthorization();
        }

        var cropEndpoint = endpoints.MapPost(
            $"{options.RoutePrefix}/{{id:int}}/crop",
            async (
                int id,
                [FromBody] MediaCropRequest request,
                [FromServices] IDbContextFactory<TDbContext> dbFactory,
                [FromServices] IMediaUploadSettings settings,
                CancellationToken cancellationToken) =>
            {
                if (request.Width < 1 || request.Height < 1)
                {
                    return Results.BadRequest(new { error = "Crop width and height must be at least 1 pixel." });
                }

                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
                var result = await MediaUploadProcessor.CropAsync(id, request, settings, db, cancellationToken);

                if (!result.Success || result.Asset is null)
                {
                    return Results.BadRequest(new { error = result.Message });
                }

                return Results.Ok(result.Asset);
            });

        if (!string.IsNullOrWhiteSpace(options.PostAuthorizationPolicy))
        {
            cropEndpoint.RequireAuthorization(options.PostAuthorizationPolicy);
        }
        else if (options.RequireAuthorizationForPost)
        {
            cropEndpoint.RequireAuthorization();
        }

        return endpoints;
    }

    public static async Task<bool> DeleteMediaAssetAsync<TDbContext>(
        int id,
        IDbContextFactory<TDbContext> dbFactory,
        IMediaUploadSettings settings,
        ILogger? logger = null,
        CancellationToken cancellationToken = default)
        where TDbContext : DbContext, IMediaAssetDbContext
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var asset = await db.MediaAssets.FindAsync([id], cancellationToken);
        if (asset is null)
        {
            return false;
        }

        var storedFileName = asset.StoredFileName;
        var thumbnailFileName = asset.ThumbnailFileName;

        db.MediaAssets.Remove(asset);
        await db.SaveChangesAsync(cancellationToken);

        DeleteFileSafe(Path.Combine(settings.StoragePath, storedFileName), logger);

        if (!string.IsNullOrEmpty(thumbnailFileName))
        {
            DeleteFileSafe(Path.Combine(settings.StoragePath, thumbnailFileName), logger);
        }

        return true;
    }

    private static string? BuildCacheControlHeader(bool isPrivate, MediaEndpointOptions options)
    {
        if (options.CacheMaxAge <= TimeSpan.Zero)
        {
            return null;
        }

        var visibility = isPrivate ? "private" : "public";
        var maxAgeSeconds = (long)options.CacheMaxAge.TotalSeconds;
        var immutable = options.ImmutableCache ? ", immutable" : string.Empty;

        return $"{visibility}, max-age={maxAgeSeconds}{immutable}";
    }

    private static void DeleteFileSafe(string fullPath, ILogger? logger)
    {
        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger?.LogWarning(ex, "Failed to delete media file '{FilePath}' from disk.", fullPath);
        }
    }
}
