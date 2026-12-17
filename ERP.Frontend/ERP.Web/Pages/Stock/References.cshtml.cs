using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Stock;

public sealed class ReferencesModel(StockApiClient stock) : PageModel
{
    public IReadOnlyList<StockItemGroupVm> Groups { get; private set; } = [];
    public IReadOnlyList<StockUnitVm> Units { get; private set; } = [];
    public IReadOnlyList<StockMovementTypeVm> MovementTypes { get; private set; } = [];
    public IReadOnlyList<StockCenterVm> Centers { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        var groups = stock.ItemGroupsAsync(ct); var units = stock.UnitsAsync(ct);
        var types = stock.MovementTypesAsync(ct); var centers = stock.CentersAsync(ct);
        await Task.WhenAll(groups, units, types, centers);
        Groups = await groups; Units = await units; MovementTypes = await types; Centers = await centers;
    }
}
