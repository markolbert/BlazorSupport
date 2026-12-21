using System.Security.Claims;
using System.Reflection;
using System.Runtime.CompilerServices;


using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace J4JSoftware.BlazorSupport.Components;

public partial class NavMenuTree
{
    [ CascadingParameter ]
    private Task<AuthenticationState>? AuthStateTask { get; set; }

    [ Parameter, EditorRequired ]
    public MenuItems Items { get; set; } = new();

    [ Parameter ]
    public MenuPosition Position { get; set; } = MenuPosition.Left;

    [ Parameter ]
    public bool IsRoot { get; set; } = true;

    private ClaimsPrincipal? _user;
    private readonly List<MenuItem> _flattenedItems = [];
    private readonly HashSet<MenuItem> _visibleItems = [];
    private ElementReference _rootElement;
    private IJSObjectReference? _jsModule;
    private DotNetObjectReference<NavMenuTree>? _dotNetRef;
    private string _currentRelativeUri = string.Empty;

    protected override async Task OnParametersSetAsync()
    {
        if( AuthStateTask is not null )
        {
            var authState = await AuthStateTask;
            _user = authState.User;
        }
        else _user = null;

        await RefreshVisibilityAsync();
    }

    protected override void OnInitialized()
    {
        _currentRelativeUri = GetNormalizedRelativeUri( NavigationManager.Uri );

        if( !IsRoot )
            return;

        NavigationManager.LocationChanged += OnLocationChanged;

        _flattenedItems.Clear();
        _flattenedItems.AddRange(Items.ToRoot().Flatten());

        if( Position == MenuPosition.Top )
            ExpandActiveBranch( _flattenedItems);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || !IsRoot || Position != MenuPosition.Top)
            return;

        try
        {
            _jsModule = await Js.InvokeAsync<IJSObjectReference>("import", GetJsModulePath());
            _dotNetRef = DotNetObjectReference.Create(this);
            await _jsModule.InvokeVoidAsync("registerClickOutside", _rootElement, _dotNetRef);
        }
        catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or InvalidOperationException)
        {
            // Circuit disconnected, render aborted, or prerendering
            _dotNetRef?.Dispose();
            _dotNetRef = null;
        }
        catch (JSException)
        {
            // Failed to import module or invoke JS function
            _dotNetRef?.Dispose();
            _dotNetRef = null;
        }
    }

    private static string GetJsModulePath()
    {
        var assembly = typeof(NavMenuTree).Assembly;
        var packageId = assembly
                       .GetCustomAttributes<AssemblyMetadataAttribute>()
                       .FirstOrDefault(a => a.Key == "PackageId")?.Value;

        // Fallback to AssemblyName when referenced as a project rather than a packed NuGet
        var baseName = !string.IsNullOrWhiteSpace(packageId)
            ? packageId
            : assembly.GetName().Name;

        return $"./_content/{baseName}/Components/NavMenuTree.razor.js";
    }

    private async Task RefreshVisibilityAsync()
    {
        _visibleItems.Clear();

        var filtered = new List<MenuItem>();

        foreach (var item in _flattenedItems)
        {
            if (item.IsSeparator)
            {
                // Skip leading separators and consecutive separators
                if (filtered.Count == 0 || filtered[^1].IsSeparator)
                    continue;

                filtered.Add(item);
                continue;
            }

            if (!await IsItemVisibleAsync(item))
                continue;

            // For folders without an Href or CustomContent, ensure at least one descendant is visible
            if (item.HasChildren &&
                string.IsNullOrEmpty(item.Href) &&
                item.CustomContent is null &&
                !await HasAnyVisibleDescendantAsync(item.Children.Items))
                continue;

            filtered.Add(item);
        }

        // Drop any trailing separator left behind after hidden items
        while (filtered.Count > 0 && filtered[^1].IsSeparator)
        {
            filtered.RemoveAt(filtered.Count - 1);
        }

        foreach (var item in filtered)
        {
            _visibleItems.Add(item);
        }
    }

    private async Task<bool> HasAnyVisibleDescendantAsync(IEnumerable<MenuItem> children)
    {
        foreach (var child in children)
        {
            if (!await IsItemVisibleAsync(child))
                continue;

            if (!child.HasChildren || !string.IsNullOrEmpty(child.Href) || child.CustomContent is not null)
                return true;

            if (await HasAnyVisibleDescendantAsync(child.Children.Items))
                return true;
        }

        return false;
    }

    private async Task<bool> IsItemVisibleAsync(MenuItem item)
    {
        var isAuthenticated = _user?.Identity?.IsAuthenticated == true;

        if (item.HideWhenAuthenticated && isAuthenticated)
            return false;

        if (item.RequiresAuthentication && !isAuthenticated)
            return false;

        if (!string.IsNullOrWhiteSpace(item.Roles))
        {
            if (!isAuthenticated)
                return false;

            var allowedRoles = item.Roles.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (!allowedRoles.Any(role => _user!.IsInRole(role)))
                return false;
        }

        if( string.IsNullOrWhiteSpace( item.Policy ) )
            return true;

        if (_user is null)
            return false;

        var authResult = await AuthorizationService.AuthorizeAsync(_user, item.Policy);

        return authResult.Succeeded;
    }

    private void OnLocationChanged( object? sender, LocationChangedEventArgs e )
    {
        _currentRelativeUri = GetNormalizedRelativeUri( e.Location );

        if( Position == MenuPosition.Top )
            CollapseRecursive( _flattenedItems );
        else ExpandActiveBranch( _flattenedItems );

        StateHasChanged();
    }

    private void Toggle( MenuItem item )
    {
        var shouldExpand = !item.IsExpanded;

        if( shouldExpand && IsRoot && Position == MenuPosition.Top )
        {
            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach( var sibling in _flattenedItems )
            {
                if( ReferenceEquals( sibling, item ) )
                    continue;

                sibling.IsExpanded = false;

                if( sibling.HasChildren )
                    CollapseRecursive( sibling.Children.Items );
            }
        }

        item.IsExpanded = shouldExpand;
    }

    private void HandleLeafClick()
    {
        if( Position == MenuPosition.Top )
            CollapseRecursive( _flattenedItems );
    }

    private string GetSeparatorClass() => Position switch
    {
        MenuPosition.Top when !IsRoot => "dropdown-divider",
        MenuPosition.Top => "vr mx-2 my-auto opacity-25 d-none d-sm-block",
        _ => "my-2 border-top opacity-25"
    };

    [ JSInvokable ]
    public void CloseAll()
    {
        if( CollapseRecursive( _flattenedItems ) )
            StateHasChanged();
    }

    private bool ContainsActiveRoute( MenuItem item )
    {
        if( !string.IsNullOrEmpty( item.Href )
            && string.Equals( GetNormalizedRelativeUri( item.Href ),
                              _currentRelativeUri,
                              StringComparison.OrdinalIgnoreCase ) )
            return true;

        return item.HasChildren && item.Children.Items.Any( ContainsActiveRoute );
    }

    private bool ExpandActiveBranch( IEnumerable<MenuItem> items )
    {
        var anyActive = false;

        foreach( var item in items )
        {
            var isMatch = !string.IsNullOrEmpty( item.Href )
                          && string.Equals( GetNormalizedRelativeUri( item.Href ),
                                            _currentRelativeUri,
                                            StringComparison.OrdinalIgnoreCase );

            var hasActiveChild = item.HasChildren && ExpandActiveBranch( item.Children.Items );

            if( hasActiveChild )
                item.IsExpanded = true;

            if( isMatch || hasActiveChild )
                anyActive = true;
        }

        return anyActive;
    }

    private string GetNormalizedRelativeUri( string uri )
    {
        var relative = uri.StartsWith( "http", StringComparison.OrdinalIgnoreCase )
            ? NavigationManager.ToBaseRelativePath( uri )
            : uri;

        var path = relative.Split( '?', '#' )[ 0 ].Trim( '/' ).ToLowerInvariant();
        return string.IsNullOrEmpty( path ) ? "/" : $"/{path}";
    }

    private static bool CollapseRecursive( IEnumerable<MenuItem> items )
    {
        var changed = false;
        foreach( var item in items )
        {
            if( item.IsExpanded )
            {
                item.IsExpanded = false;
                changed = true;
            }

            if( item.HasChildren && CollapseRecursive( item.Children.Items ) )
            {
                changed = true;
            }
        }

        return changed;
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);

        if( IsRoot )
            NavigationManager.LocationChanged -= OnLocationChanged;

        if( _jsModule is not null )
        {
            try
            {
                await _jsModule.InvokeVoidAsync( "unregisterClickOutside", _rootElement );
                await _jsModule.DisposeAsync();
            }
            catch( JSDisconnectedException )
            {
                // Circuit already closed
            }
        }

        _dotNetRef?.Dispose();
    }

    private string GetListClass() =>
#pragma warning disable CS8524 // The switch expression does not handle some values of its input type (it is not exhaustive) involving an unnamed enum value.
        Position switch
#pragma warning restore CS8524 // The switch expression does not handle some values of its input type (it is not exhaustive) involving an unnamed enum value.
        {
            MenuPosition.Right or MenuPosition.Left when IsRoot => "nav flex-column nav-pills",
            MenuPosition.Right or MenuPosition.Left =>
                "nav flex-column ms-3 ps-2 border-start border-secondary-subtle",
            MenuPosition.Top when IsRoot =>
                "navbar-nav flex-row flex-wrap gap-1",
            MenuPosition.Top => "dropdown-menu show"
        };

    private string GetItemClass( MenuItem item ) =>
        Position switch
        {
            MenuPosition.Top when IsRoot && item.HasChildren =>
                "nav-item dropdown position-relative",
            MenuPosition.Top when !IsRoot && item.HasChildren =>
                "dropdown-submenu position-relative",
            _ => "nav-item"
        };

    private string GetToggleClass( MenuItem item )
    {
        var expanded = item.IsExpanded ? "show" : "";
        var activeParent = ContainsActiveRoute( item ) ? "active-parent" : "";

        return Position switch
        {
            MenuPosition.Top when IsRoot =>
                $"nav-link dropdown-toggle d-flex align-items-center {expanded} {activeParent}",
            MenuPosition.Top =>
                $"dropdown-item dropdown-toggle d-flex align-items-center w-100 text-start {expanded} {activeParent}",
            _ =>
                $"nav-link d-flex align-items-center w-100 text-start {expanded} {activeParent}"
        };
    }

    private string GetLinkClass() =>
        Position == MenuPosition.Top && !IsRoot
            ? "dropdown-item d-flex align-items-center"
            : "nav-link d-flex align-items-center";
}
