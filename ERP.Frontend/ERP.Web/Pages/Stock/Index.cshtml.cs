using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Stock;

public sealed class IndexModel(StockApiClient stock) : PageModel
{
    public IReadOnlyList<StockWarehouseVm> Warehouses { get; private set; } = [];
    public IReadOnlyList<StockMovementTypeVm> MovementTypes { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        Warehouses = await stock.WarehousesAsync(null, ct);
        MovementTypes = await stock.MovementTypesAsync(ct);
    }
}
