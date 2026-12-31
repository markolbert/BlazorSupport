namespace J4JSoftware.BlazorSupport.Components;

using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.JSInterop;

public partial class MediaUpload<TDbContext> : ComponentBase, IAsyncDisposable
where TDbContext : DbContext, IMediaAssetDbContext
{
    [Inject]
    private IMediaUploadSettings Settings { get; set; } = null!;
    
    [Inject] 
    private IJSRuntime Js { get; set; } = null!;

    [Inject]
    private AntiforgeryStateProvider AntiforgeryStateProvider { get; set; } = null!;

    [Parameter]
    public string EndpointUrl { get; set; } = "/media";

    [Parameter]
    public bool ShowProgressBar { get; set; } = true;

    [Parameter]
    public bool ConvertGifToWebp { get; set; }

    [Parameter]
    public int? FullImageWebpQuality { get; set; }

    [Parameter]
    public int? ThumbnailWebpQuality { get; set; }

    [Parameter]
    public EventCallback<IReadOnlyList<MediaAsset>> OnUploadCompleted { get; set; }

    private ElementReference _fileInput;
    private IJSObjectReference? _module;
    private DotNetObjectReference<MediaUpload<TDbContext>>? _dotNetRef;

    private bool _isUploading;
    private int _progressPercent;
    private readonly List<MediaUploadResult> _results = [];

    // ReSharper disable once ClassNeverInstantiated.Local
    private sealed record UploadResponse(
        List<MediaAsset> Uploaded,
        List<MediaUploadResult> Results,
        bool Canceled);

    private string AcceptedMimeTypes =>
        string.Join(',', Settings.ConvertibleImageTypes
            .Concat(Settings.AllowedPassthroughTypes)
            .Distinct(StringComparer.OrdinalIgnoreCase));

    [JSInvokable]
    public Task ReportUploadProgress(int percent)
    {
        _progressPercent = Math.Clamp(percent, 0, 100);
        return InvokeAsync(StateHasChanged);
    }

    private async Task StartUploadAsync()
    {
        if( _isUploading ) return;

        _results.Clear();
        _isUploading = true;
        _progressPercent = 0;

        try
        {
            var token = AntiforgeryStateProvider.GetAntiforgeryToken();

            _module ??= await Js.InvokeAsync<IJSObjectReference>(
                "import", GetJsModulePath());

            _dotNetRef ??= DotNetObjectReference.Create(this);

            var targetUrl = EndpointUrl;

            if (ConvertGifToWebp)
            {
                targetUrl = QueryHelpers.AddQueryString(targetUrl, "convertGifToWebp", "true");
            }

            if (FullImageWebpQuality.HasValue)
            {
                var clampedFullQuality = Math.Clamp(
                    FullImageWebpQuality.Value,
                    MediaUploadProcessor.MinWebpQuality,
                    MediaUploadProcessor.MaxWebpQuality);
                targetUrl = QueryHelpers.AddQueryString(targetUrl, "fullImageWebpQuality", clampedFullQuality.ToString());
            }

            if (ThumbnailWebpQuality.HasValue)
            {
                var clampedThumbQuality = Math.Clamp(
                    ThumbnailWebpQuality.Value,
                    MediaUploadProcessor.MinWebpQuality,
                    MediaUploadProcessor.MaxWebpQuality);
                targetUrl = QueryHelpers.AddQueryString(targetUrl, "thumbnailWebpQuality", clampedThumbQuality.ToString());
            }

            var response = await _module.InvokeAsync<UploadResponse?>(
             "uploadFiles",
             _fileInput,
             targetUrl,
             _dotNetRef,
             token?.FormFieldName,
             token?.Value);

            if (response?.Canceled == true)
            {
                _results.Add(new MediaUploadResult(false, "Upload canceled."));
                return;
            }

            if (response?.Results is not null)
            {
                _results.AddRange(response.Results);
            }

            if (response?.Uploaded is { Count: > 0 } uploaded && OnUploadCompleted.HasDelegate)
            {
                await OnUploadCompleted.InvokeAsync(uploaded);
            }
        }
        catch( JSException ex )
        {
            _results.Add( new MediaUploadResult( false, ex.Message ) );
        }
        finally
        {
            _isUploading = false;
            StateHasChanged();
        }
    }

    private async Task CancelUploadAsync()
    {
        if (!_isUploading || _module is null) return;

        try
        {
            await _module.InvokeVoidAsync("cancelUpload");
        }
        catch (JSDisconnectedException)
        {
            // Circuit already disconnected; nothing left to cancel on the client
        }
    }

    private static string GetJsModulePath()
    {
        var assembly = typeof(MediaUpload<TDbContext>).Assembly;
        var packageId = assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "PackageId")?.Value;

        // Fallback to AssemblyName when referenced as a project rather than a packed NuGet
        var baseName = !string.IsNullOrWhiteSpace(packageId)
            ? packageId
            : assembly.GetName().Name;

        return $"./_content/{baseName}/Components/MediaUpload.razor.js";
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);

        if (_module is not null)
        {
            try
            {
                if (_isUploading)
                {
                    await _module.InvokeVoidAsync("cancelUpload");
                }

                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // Circuit already disconnected; nothing left to cancel or dispose on the client
            }
        }

        _dotNetRef?.Dispose();
    }
}