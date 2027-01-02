namespace J4JSoftware.BlazorSupport;

public class MapEntry
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public double CenterLat { get; set; } = 39.8283;
    public double CenterLng { get; set; } = -98.5795;
    public int Zoom { get; set; } = 4;
    public int HeightPx { get; set; } = 400;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastEditedUtc { get; set; }

    public List<MapMarker> Markers { get; set; } = [];
}

public class MapMarker
{
    public int Id { get; set; }
    public int MapEntryId { get; set; }
    public MapEntry? MapEntry { get; set; }

    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? PopupHtml { get; set; }
    public string? LinkUrl { get; set; }
    public bool OpenInNewTab { get; set; }
    public string IconColor { get; set; } = "#2b6cb0";
    public int SortOrder { get; set; }
}

public sealed record MapSummaryDto(
    int Id,
    string Title,
    double CenterLat,
    double CenterLng,
    int Zoom,
    int HeightPx,
    int MarkerCount);

public sealed record MapDto(
    int Id,
    string Title,
    double CenterLat,
    double CenterLng,
    int Zoom,
    int HeightPx,
    IReadOnlyList<MapMarkerDto> Markers);

public sealed record MapMarkerDto(
    int Id,
    double Latitude,
    double Longitude,
    string Title,
    string? PopupHtml,
    string? LinkUrl,
    bool OpenInNewTab,
    string IconColor);

public sealed record MapSearchResult(
    string DisplayName,
    double Latitude,
    double Longitude);

