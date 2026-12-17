using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Stock;

public sealed class LocationsModel(StockApiClient stock) : PageModel
{
    public decimal? StoreNo { get; private set; }
    public string? Query { get; private set; }
    public IReadOnlyList<StockLocationVm> Locations { get; private set; } = [];
    public IReadOnlyList<StockLocationBalanceVm> Balances { get; private set; } = [];

    public async Task OnGetAsync(decimal? storeNo, string? q, CancellationToken ct)
    {
        StoreNo = storeNo; Query = q?.Trim();
        Locations = await stock.LocationsAsync(StoreNo, ct);
        Balances = await stock.LocationBalancesAsync(StoreNo, Query, ct);
    }
}
