using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Stock;

public sealed class ReportsModel(StockApiClient stock) : PageModel
{
    public IReadOnlyList<StockBalanceVm> Balances { get; private set; } = [];
    public IReadOnlyList<StockMovementVm> Movements { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        var balances = stock.BalancesAsync(null, null, ct);
        var movements = stock.MovementsAsync(null, null, null, null, null, null, ct);
        await Task.WhenAll(balances, movements);
        Balances = await balances; Movements = await movements;
    }
}
