namespace J4JSoftware.BlazorSupport;

public abstract class MenuNodeItem
{
    public string Title { get; internal set; } = string.Empty;
    public string? IconCssClass { get; internal set; }

    // Optional authorization / visibility filters
    public bool RequiresAuthentication { get; internal set; }
    public bool HideWhenAuthenticated { get; internal set; }

    public string? Roles { get; internal set; }
    public string? Policies { get; internal set; }

    public bool IsExpanded { get; internal set; }
}
