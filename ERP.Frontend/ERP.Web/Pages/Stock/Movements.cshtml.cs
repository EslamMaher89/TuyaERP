using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Stock;

public sealed class MovementsModel(StockApiClient stock) : PageModel
{
    public string? Query { get; private set; }
    public decimal? StoreNo { get; private set; }
    public decimal? ItemNo { get; private set; }
    public decimal? MovementType { get; private set; }
    public DateTime? From { get; private set; }
    public DateTime? To { get; private set; }
    public bool ReturnsOnly { get; private set; }
    public IReadOnlyList<StockMovementTypeVm> Types { get; private set; } = [];
    public IReadOnlyList<StockMovementVm> Movements { get; private set; } = [];

    public async Task OnGetAsync(string? q, decimal? storeNo, decimal? itemNo, decimal? movementType, DateTime? from, DateTime? to, bool returns, CancellationToken ct)
    {
        Query = q?.Trim(); StoreNo = storeNo; ItemNo = itemNo; From = from; To = to; ReturnsOnly = returns;
        MovementType = returns ? 3 : movementType;
        Types = await stock.MovementTypesAsync(ct);
        Movements = await stock.MovementsAsync(Query, MovementType, StoreNo, ItemNo, From, To, ct);
    }
}
