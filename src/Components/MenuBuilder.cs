namespace J4JSoftware.BlazorSupport;

public class MenuBuilder
{
    private readonly CursorStack<List<MenuItem>> _cursorStack = new();

    public MenuBuilder()
    {
        _cursorStack.Push( [] );
    }

    public bool Built { get; private set; }

    internal bool RequiresAuthorization { get; set; }
    internal bool HideWhenAuthenticated { get; set; }
    internal string? Roles { get; set; }
    internal string? Policies { get; set; }

    internal void AddItem( MenuItem menuItem )
    {
        menuItem.RequiresAuthentication = RequiresAuthorization;
        menuItem.HideWhenAuthenticated = HideWhenAuthenticated;
        menuItem.Roles = Roles;
        menuItem.Policies = Policies;

        _cursorStack.Current.Add( menuItem );
    }

    internal void StartSubMenu( MenuItem childNode )
    {
        childNode.RequiresAuthentication = RequiresAuthorization;
        childNode.HideWhenAuthenticated = HideWhenAuthenticated;
        childNode.Roles = Roles;
        childNode.Policies = Policies;

        _cursorStack.Current.Add( childNode );

        _cursorStack.Push( childNode.Children );
    }

    internal void EndSubMenu() => _cursorStack.Back();

    public List<MenuItem> Build()
    {
        if( Built )
            throw new InvalidOperationException( $"Cannot re-build a {nameof( MenuBuilder )}" );

        Built = true;

        return _cursorStack.Root;
    }
}
