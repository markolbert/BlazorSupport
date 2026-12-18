using Microsoft.AspNetCore.Components;

namespace J4JSoftware.BlazorSupport;

public class MenuItem
{
    public static MenuItem Separator() => new() { IsSeparator = true };

    public bool IsSeparator { get; private set; }

    public string Title { get; set; } = string.Empty;
    public string? Href { get; set; }
    public string? IconCssClass { get; set; }
    public bool IsExpanded { get; set; }

    // Optional authorization / visibility filters
    public bool RequiresAuthentication { get; set; }
    public bool HideWhenAuthenticated { get; set; }

    // Arbitrary Razor markup (forms, buttons, custom widgets)
    public RenderFragment? CustomContent { get; set; }

    public string? Roles { get; set; }
    public string? Policy { get; set; }

    public List<MenuItem> Children { get; set; } = [];

    public bool HasChildren => Children.Count > 0;
}