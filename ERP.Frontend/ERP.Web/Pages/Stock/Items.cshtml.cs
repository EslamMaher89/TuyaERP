using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Stock;

public sealed class ItemsModel(StockApiClient stock) : PageModel
{
    public string? Query { get; private set; }
    public IReadOnlyList<StockItemVm> Items { get; private set; } = [];
    public IReadOnlyList<StockItemGroupVm> Groups { get; private set; } = [];

    public async Task OnGetAsync(string? q, CancellationToken ct)
    {
        Query = q?.Trim();
        Items = await stock.ItemsAsync(Query, ct);
        Groups = await stock.ItemGroupsAsync(ct);
    }
}
