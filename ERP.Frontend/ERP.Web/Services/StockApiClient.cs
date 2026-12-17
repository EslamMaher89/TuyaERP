using System.Net.Http.Json;
using ERP.Web.Pages.Stock;

namespace ERP.Web.Services;

public sealed class StockApiClient(HttpClient httpClient)
{
    public Task<List<StockWarehouseVm>> WarehousesAsync(string? q, CancellationToken ct) => GetAsync<StockWarehouseVm>("/api/stock/warehouses", q, ct);
    public Task<List<StockItemVm>> ItemsAsync(string? q, CancellationToken ct) => GetAsync<StockItemVm>("/api/stock/items", q, ct);
    public Task<List<StockItemGroupVm>> ItemGroupsAsync(CancellationToken ct) => GetAsync<StockItemGroupVm>("/api/stock/item-groups", null, ct);
    public Task<List<StockUnitVm>> UnitsAsync(CancellationToken ct) => GetAsync<StockUnitVm>("/api/stock/units", null, ct);
    public Task<List<StockMovementTypeVm>> MovementTypesAsync(CancellationToken ct) => GetAsync<StockMovementTypeVm>("/api/stock/movement-types", null, ct);
    public Task<List<StockCenterVm>> CentersAsync(CancellationToken ct) => GetAsync<StockCenterVm>("/api/stock/centers", null, ct);
    public Task<List<StockLocationVm>> LocationsAsync(decimal? storeNo, CancellationToken ct) =>
        GetAsync<StockLocationVm>("/api/stock/locations" + (storeNo.HasValue ? $"?storeNo={storeNo.Value}" : string.Empty), null, ct);

    public Task<List<StockBalanceVm>> BalancesAsync(decimal? storeNo, string? q, CancellationToken ct)
    {
        var query = new List<string> { "limit=500" };
        if (storeNo.HasValue) query.Add($"storeNo={storeNo.Value}");
        if (!string.IsNullOrWhiteSpace(q)) query.Add($"q={Uri.EscapeDataString(q.Trim())}");
        return GetAsync<StockBalanceVm>("/api/stock/balances?" + string.Join('&', query), null, ct);
    }

    public Task<List<StockLocationBalanceVm>> LocationBalancesAsync(decimal? storeNo, string? q, CancellationToken ct)
    {
        var query = new List<string> { "limit=500" };
        if (storeNo.HasValue) query.Add($"storeNo={storeNo.Value}");
        if (!string.IsNullOrWhiteSpace(q)) query.Add($"q={Uri.EscapeDataString(q.Trim())}");
        return GetAsync<StockLocationBalanceVm>("/api/stock/location-balances?" + string.Join('&', query), null, ct);
    }

    public Task<List<StockMovementVm>> MovementsAsync(string? q, decimal? movementType, decimal? storeNo, decimal? itemNo, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var query = new List<string> { "limit=500" };
        if (movementType.HasValue) query.Add($"movementType={movementType.Value}");
        if (storeNo.HasValue) query.Add($"storeNo={storeNo.Value}");
        if (itemNo.HasValue) query.Add($"itemNo={itemNo.Value}");
        if (from.HasValue) query.Add($"from={from.Value:yyyy-MM-dd}");
        if (to.HasValue) query.Add($"to={to.Value:yyyy-MM-dd}");
        if (!string.IsNullOrWhiteSpace(q)) query.Add($"q={Uri.EscapeDataString(q.Trim())}");
        return GetAsync<StockMovementVm>("/api/stock/movements?" + string.Join('&', query), null, ct);
    }

    private async Task<List<T>> GetAsync<T>(string path, string? q, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(q)) path += (path.Contains('?') ? "&" : "?") + "q=" + Uri.EscapeDataString(q.Trim());
        return await httpClient.GetFromJsonAsync<List<T>>(path, ct) ?? [];
    }
}
