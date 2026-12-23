namespace J4JSoftware.BlazorSupport;

public class MenuNode : MenuNodeItem
{
    internal MenuNode()
    {
    }

    internal List<MenuItem> Items = [];

    public MenuNode? Parent { get; internal set; }
}
