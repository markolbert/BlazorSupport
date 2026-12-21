namespace J4JSoftware.BlazorSupport;

public class MenuItems
{
    public MenuItems? Parent { get; internal set; }

    internal List<MenuItem> Items = [];

    public void Clear() => Items.Clear();

    internal void Add( MenuItem menuItem ) => Items.Add( menuItem );

    public IEnumerable<MenuItem> Flatten()
    {
        var visited = new HashSet<MenuItem>(ReferenceEqualityComparer.Instance);

        return FlattenCore(this, visited);

        static IEnumerable<MenuItem> FlattenCore(
            MenuItems menuItems,
            HashSet<MenuItem> seen
        )
        {
            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach( var item in menuItems.Items )
            {
                // Skip if we've already visited this exact instance
                if( !seen.Add( item ) )
                    continue;

                yield return item;

                foreach( var descendant in FlattenCore( item.Children, seen ) )
                {
                    yield return descendant;
                }
            }
        }
    }

}
