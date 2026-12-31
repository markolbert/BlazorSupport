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
    private enum UploadMode
    {
        AutoBySize,
        AlwaysInputFile,
        AlwaysXhr
    }

    [Inject]
    private IDbContextFactory<TDbContext> DbFactory { get; set; } = null!;

    [Inject]
    private IMediaUploadSettings Settings { get; set; } = null!;

    [Inject]
    private IJSRuntime Js { get; set; } = null!;

    [Inject]
    private AntiforgeryStateProvider AntiforgeryStateProvider { get; set; } = null!;

    [Parameter]
    public string EndpointUrl { get; set; } = "/media";

    [Parameter]
    public string? EditUrl { get; set; } = "/media/edit";

    [Parameter]
    public bool ShowProgressBar { get; set; } = true;

    [Parameter]
    public bool ConvertGifToWebp { get; set; }

    [Parameter]
    public int? FullImageWebpQuality { get; set; }

    [Parameter]
    public int? ThumbnailWebpQuality { get; set; }

    [Parameter]
    public bool? OfferUploadOptions { get; set; }

    [Parameter]
    public bool ShowRecentlyUploaded { get; set; } = true;

    [Parameter]
    public int RecentCount { get; set; } = 12;

    [Parameter]
    public EventCallback<IReadOnlyList<MediaAsset>> OnUploadCompleted { get; set; }

    private UploadMode _selectedMode = UploadMode.AutoBySize;
    private int _inputFileThresholdMb = 10;
    private bool _showProgressBar = true;
    private bool _convertGifToWebp;
    private int _fullImageWebpQuality;
    private int _thumbnailWebpQuality;

    private InputFile? _inputFile;
    private ElementReference _xhrFileInput;
    private IJSObjectReference? _module;
    private DotNetObjectReference<MediaUpload<TDbContext>>? _dotNetRef;

    private bool _isUploading;
    private bool _isXhrUploading;
    private int _xhrProgressPercent;
    private int _processedCount;
    private int _totalCount;
    private int _xhrFileCount;
    private int _inputKey;

    private readonly List<MediaUploadResult> _results = [];
    private readonly List<MediaAsset> _uploadedAssets = [];
    private readonly List<int> _lastUploadedIds = [];

    // ReSharper disable once ClassNeverInstantiated.Local
    private sealed record UploadResponse(
        List<MediaAsset> Uploaded,
        List<MediaUploadResult> Results,
        bool Canceled);

    private bool EffectiveOfferUploadOptions => OfferUploadOptions ?? Settings.OfferUploadOptions;

    private int ProgressPercent =>
        _totalCount > 0 ? (int)Math.Round((double)_processedCount / _totalCount * 100) : 0;

    private int ActiveProgressPercent => _isXhrUploading ? _xhrProgressPercent : ProgressPercent;

    private string UploadStatusText => _isXhrUploading
        ? (_showProgressBar
            ? (_xhrFileCount > 0
                ? $"Uploading {_xhrFileCount} large file(s) via XHR... {_xhrProgressPercent}%"
                : $"Uploading... {_xhrProgressPercent}%")
            : (_xhrFileCount > 0
                ? $"Uploading {_xhrFileCount} large file(s) via XHR..."
                : "Uploading..."))
        : (_showProgressBar
            ? $"Processing file {_processedCount} of {_totalCount}... {ProgressPercent}%"
            : $"Processing file {_processedCount} of {_totalCount}...");

    private string AcceptedMimeTypes =>
        string.Join(',', Settings.ConvertibleImageTypes
            .Concat(Settings.AllowedPassthroughTypes)
            .Distinct(StringComparer.OrdinalIgnoreCase));

    protected override async Task OnInitializedAsync()
    {
        _showProgressBar = ShowProgressBar;
        _convertGifToWebp = ConvertGifToWebp;

        _fullImageWebpQuality = Math.Clamp(
            FullImageWebpQuality ?? Settings.FullImageWebpQuality,
            MediaUploadProcessor.MinWebpQuality,
            MediaUploadProcessor.MaxWebpQuality);
        _thumbnailWebpQuality = Math.Clamp(
            ThumbnailWebpQuality ?? Settings.ThumbnailWebpQuality,
            MediaUploadProcessor.MinWebpQuality,
            MediaUploadProcessor.MaxWebpQuality);

        if (ShowRecentlyUploaded && RecentCount > 0)
        {
            await using var db = await DbFactory.CreateDbContextAsync();
            var recent = await db.MediaAssets
                .AsNoTracking()
                .OrderByDescending(a => a.UploadedUtc)
                .Take(RecentCount)
                .ToListAsync();

            _uploadedAssets.AddRange(recent);
        }
    }

    private void ClampWebpQualities()
    {
        _fullImageWebpQuality = Math.Clamp(
            _fullImageWebpQuality,
            MediaUploadProcessor.MinWebpQuality,
            MediaUploadProcessor.MaxWebpQuality);
        _thumbnailWebpQuality = Math.Clamp(
            _thumbnailWebpQuality,
            MediaUploadProcessor.MinWebpQuality,
            MediaUploadProcessor.MaxWebpQuality);
    }

    [JSInvokable]
    public Task ReportUploadProgress(int percent)
    {
        _xhrProgressPercent = Math.Clamp(percent, 0, 100);
        return InvokeAsync(StateHasChanged);
    }

    private async Task StartXhrOnlyUploadAsync()
    {
        if (_isUploading) return;

        _results.Clear();
        _isUploading = true;
        _xhrFileCount = 0;

        var newlyUploaded = new List<MediaAsset>();

        try
        {
            await UploadViaXhrAsync(_xhrFileInput, fileIndices: null, newlyUploaded);

            if (newlyUploaded.Count > 0)
            {
                await NotifyAssetsUploadedAsync(newlyUploaded);
            }
        }
        finally
        {
            _isXhrUploading = false;
            _isUploading = false;
        }
    }

    private async Task HandleInputFilesSelected(InputFileChangeEventArgs e)
    {
        if (_isUploading) return;

        IReadOnlyList<IBrowserFile> files;
        try
        {
            files = e.GetMultipleFiles(Settings.MaxFileCount);
        }
        catch (InvalidOperationException ex)
        {
            _results.Clear();
            _results.Add(new MediaUploadResult(false, ex.Message));
            return;
        }

        _results.Clear();
        _isUploading = true;
        _processedCount = 0;
        _totalCount = files.Count;

        var thresholdBytes = (long)_inputFileThresholdMb * 1024 * 1024;
        var newlyUploaded = new List<MediaAsset>();
        var largeFileIndices = new List<int>();

        try
        {
            await using var db = await DbFactory.CreateDbContextAsync();

            for (var i = 0; i < files.Count; i++)
            {
                var file = files[i];

                if (_selectedMode == UploadMode.AutoBySize && file.Size > thresholdBytes)
                {
                    largeFileIndices.Add(i);
                    continue;
                }

                _processedCount++;
                StateHasChanged();

                MediaUploadResult result;
                try
                {
                    await using var stream = file.OpenReadStream(Settings.MaxFileSizeBytes);
                    result = await MediaUploadProcessor.ProcessAsync(
                        stream,
                        file.Name,
                        file.ContentType,
                        Settings,
                        db,
                        convertGifToWebp: _convertGifToWebp,
                        fullImageWebpQuality: _fullImageWebpQuality,
                        thumbnailWebpQuality: _thumbnailWebpQuality);
                }
                catch (IOException ex)
                {
                    result = new MediaUploadResult(false, $"{file.Name}: {ex.Message}");
                }

                _results.Add(result);

                if (result.Success && result.Asset is not null)
                {
                    newlyUploaded.Add(result.Asset);
                }
            }

            if (largeFileIndices.Count > 0)
            {
                if (_inputFile?.Element is not { } element)
                {
                    _results.Add(new MediaUploadResult(false, "Unable to access file input element for XHR upload."));
                }
                else
                {
                    _xhrFileCount = largeFileIndices.Count;
                    await UploadViaXhrAsync(element, largeFileIndices, newlyUploaded);
                }
            }

            if (newlyUploaded.Count > 0)
            {
                await NotifyAssetsUploadedAsync(newlyUploaded);
            }
        }
        finally
        {
            _isXhrUploading = false;
            _isUploading = false;
            _inputKey++;
        }
    }

    private async Task UploadViaXhrAsync(
        ElementReference element,
        List<int>? fileIndices,
        List<MediaAsset> newlyUploaded)
    {
        _isXhrUploading = true;
        _xhrProgressPercent = 0;
        StateHasChanged();

        try
        {
            var token = AntiforgeryStateProvider.GetAntiforgeryToken();

            _module ??= await Js.InvokeAsync<IJSObjectReference>(
                "import", GetJsModulePath());

            _dotNetRef ??= DotNetObjectReference.Create(this);

            var targetUrl = BuildTargetUrl();

            var response = await _module.InvokeAsync<UploadResponse?>(
                "uploadFiles",
                element,
                targetUrl,
                _dotNetRef,
                token?.FormFieldName,
                token?.Value,
                fileIndices);

            if (response?.Canceled == true)
            {
                _results.Add(new MediaUploadResult(false, "Upload canceled."));
                return;
            }

            if (response?.Results is not null)
            {
                _results.AddRange(response.Results);
            }

            if (response?.Uploaded is { Count: > 0 } uploaded)
            {
                newlyUploaded.AddRange(uploaded);
            }
        }
        catch (JSException ex)
        {
            _results.Add(new MediaUploadResult(false, ex.Message));
        }
    }

    private string BuildTargetUrl()
    {
        var targetUrl = EndpointUrl;

        if (_convertGifToWebp)
        {
            targetUrl = QueryHelpers.AddQueryString(targetUrl, "convertGifToWebp", "true");
        }

        targetUrl = QueryHelpers.AddQueryString(
            targetUrl,
            "fullImageWebpQuality",
            _fullImageWebpQuality.ToString());

        targetUrl = QueryHelpers.AddQueryString(
            targetUrl,
            "thumbnailWebpQuality",
            _thumbnailWebpQuality.ToString());

        return targetUrl;
    }

    private string BuildEditUrl() =>
        QueryHelpers.AddQueryString(EditUrl!, "ids", string.Join(',', _lastUploadedIds));

    private async Task NotifyAssetsUploadedAsync(IReadOnlyList<MediaAsset> uploaded)
    {
        if (ShowRecentlyUploaded)
        {
            _uploadedAssets.InsertRange(0, uploaded);
        }

        _lastUploadedIds.Clear();
        _lastUploadedIds.AddRange(uploaded.Select(a => a.Id));

        if (OnUploadCompleted.HasDelegate)
        {
            await OnUploadCompleted.InvokeAsync(uploaded);
        }
    }

    private void ClearRecentlyUploaded()
    {
        _uploadedAssets.Clear();
    }

    private async Task CancelUploadAsync()
    {
        if (!_isXhrUploading || _module is null) return;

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
                if (_isXhrUploading)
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