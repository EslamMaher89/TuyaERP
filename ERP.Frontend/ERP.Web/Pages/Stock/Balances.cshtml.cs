using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Stock;

public sealed class BalancesModel(StockApiClient stock) : PageModel
{
    public string? Query { get; private set; }
    public decimal? StoreNo { get; private set; }
    public IReadOnlyList<StockBalanceVm> Balances { get; private set; } = [];

    public async Task OnGetAsync(decimal? storeNo, string? q, CancellationToken ct)
    {
        StoreNo = storeNo; Query = q?.Trim();
        Balances = await stock.BalancesAsync(StoreNo, Query, ct);
    }
}
