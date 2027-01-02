using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace J4JSoftware.BlazorSupport.Components;

public partial class J4JPager<TItem>
{
    public const int DefaultItemsPerPage = 5;

    [Inject]
    private IServiceProvider Services { get; set; } = null!;

    [Parameter]
    public List<TItem> Items { get; set; } = [];

    [Parameter]
    public int? ItemsPerPage { get; set; }

    [Parameter]
    public int PageNum { get; set; }

    [Parameter]
    public bool? ShowPageIndicator { get; set; }

    [Parameter]
    public RenderFragment<TItem>? ChildContent { get; set; }

    [Parameter]
    public RenderFragment<IEnumerable<TItem>>? PageTemplate { get; set; }

    [Parameter]
    public RenderFragment? EmptyTemplate { get; set; }

    [Parameter]
    public string? EmptyMessage { get; set; } = "No items to display.";

    [Parameter]
    public EventCallback<int> PageNumChanged { get; set; }

    private int EffectiveItemsPerPage
    {
        get
        {
            var configured = ItemsPerPage
                ?? Services?.GetService<IPagerFeatureSettings>()?.DefaultItemsPerPage
                ?? DefaultItemsPerPage;

            return configured <= 0 ? DefaultItemsPerPage : configured;
        }
    }

    private bool EffectiveShowPageIndicator =>
        ShowPageIndicator
        ?? Services?.GetService<IPagerFeatureSettings>()?.ShowPageIndicator
        ?? true;

    private int LastPage => (Items.Count - 1) / EffectiveItemsPerPage;
    private int TotalPages => LastPage + 1;

    private IEnumerable<TItem> CurrentPageItems =>
        Items.Skip(PageNum * EffectiveItemsPerPage).Take(EffectiveItemsPerPage);

    protected override void OnParametersSet()
    {
        if (ChildContent is not null && PageTemplate is not null)
            throw new InvalidOperationException( $"Provide either {nameof(ChildContent)} or {nameof(PageTemplate)}, not both.");

        if (ChildContent is null && PageTemplate is null)
            throw new InvalidOperationException($"Provide either {nameof(ChildContent)} or {nameof(PageTemplate)} (but not both).");

        // Keeps PageNum valid if the parent filters or shrinks Items
        PageNum = Math.Clamp(PageNum, 0, LastPage);
    }

    private Task ChangePageAsync(int newPage)
    {
        PageNum = Math.Clamp(newPage, 0, LastPage);

        return PageNumChanged.InvokeAsync(PageNum);
    }
}