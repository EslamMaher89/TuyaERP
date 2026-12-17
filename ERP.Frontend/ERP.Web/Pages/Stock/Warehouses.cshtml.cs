using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Stock;

public sealed class WarehousesModel(StockApiClient stock) : PageModel
{
    public string? Query { get; private set; }
    public IReadOnlyList<StockWarehouseVm> Warehouses { get; private set; } = [];

    public async Task OnGetAsync(string? q, CancellationToken ct)
    {
        Query = q?.Trim();
        Warehouses = await stock.WarehousesAsync(Query, ct);
    }
}
