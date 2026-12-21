using Microsoft.AspNetCore.Components;

namespace J4JSoftware.BlazorSupport;

public class MenuItem
{
    internal MenuItem()
    {
    }

    public bool IsSeparator { get; internal set; }

    public string Title { get; internal set; } = string.Empty;
    public string? Href { get; internal set; }
    public string? IconCssClass { get; internal set; }
    public bool IsExpanded { get; internal set; }

    // Optional authorization / visibility filters
    public bool RequiresAuthentication { get; internal set; }
    public bool HideWhenAuthenticated { get; internal set; }

    // Arbitrary Razor markup (forms, buttons, custom widgets)
    public RenderFragment? CustomContent { get; internal set; }

    public string? Roles { get; internal set; }
    public string? Policy { get; internal set; }

    public MenuItems Children { get; } = new();

    public bool HasChildren => Children.Flatten().Any();
}