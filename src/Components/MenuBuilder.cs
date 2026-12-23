namespace J4JSoftware.BlazorSupport;

public class MenuBuilder
{
    private readonly List<List<MenuItem>> _nodes = [[]];

    public bool Built { get; private set; }

    internal int CurrentLevel { get; private set; }

    internal List<MenuItem> CurrentNode
    {
        get
        {
            if( CurrentLevel < 0 || CurrentLevel >= _nodes.Count )
                throw new
                    IndexOutOfRangeException( $"Invalid menu node level {CurrentLevel} (valid values are 0..{_nodes.Count - 1}" );

            return _nodes[ CurrentLevel ];
        }
    }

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

        CurrentNode.Add( menuItem );
    }

    internal void StartSubMenu( MenuItem childNode )
    {
        childNode.RequiresAuthentication = RequiresAuthorization;
        childNode.HideWhenAuthenticated = HideWhenAuthenticated;
        childNode.Roles = Roles;
        childNode.Policies = Policies;

        CurrentNode.Add( childNode );

        _nodes.Add( childNode.Children );
        CurrentLevel++;
    }

    internal void EndSubMenu() => CurrentLevel--;

    public List<MenuItem> Build()
    {
        if( Built )
            throw new InvalidOperationException( $"Cannot re-build a {nameof( MenuBuilder )}" );

        Built = true;

        return _nodes[ 0 ];
    }

    private IEnumerable<MenuItem> Flatten()
    {
        var visited = new HashSet<MenuItem>(ReferenceEqualityComparer.Instance);

        return FlattenCore(_nodes[0], visited);

        static IEnumerable<MenuItem> FlattenCore(
            List<MenuItem> items,
            HashSet<MenuItem> seen
        )
        {
            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach (var item in items)
            {
                // Skip if we've already visited this exact instance
                if (!seen.Add(item))
                    continue;

                yield return item;

                foreach (var descendant in FlattenCore(item.Children, seen))
                {
                    yield return descendant;
                }
            }
        }
    }
}
