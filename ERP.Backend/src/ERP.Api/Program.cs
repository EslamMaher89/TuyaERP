using ERP.Infrastructure.LegacyOracle;

var builder = WebApplication.CreateBuilder(args);
var oracleOptions = new OracleConnectionOptions
{
    Host = builder.Configuration["Oracle:Host"] ?? string.Empty,
    Port = int.TryParse(builder.Configuration["Oracle:Port"], out var oraclePort) ? oraclePort : 1521,
    ServiceName = builder.Configuration["Oracle:ServiceName"] ?? string.Empty,
    UserName = builder.Configuration["Oracle:UserName"] ?? string.Empty,
    Password = builder.Configuration["Oracle:Password"] ?? string.Empty
};
builder.Services.AddSingleton(oracleOptions);
builder.Services.AddSingleton<IOracleConnectionFactory, OracleConnectionFactory>();
builder.Services.AddSingleton<OracleReadiness>();
builder.Services.AddSingleton<OracleLegalCaseReader>();
builder.Services.AddSingleton<OracleStockReader>();

var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/legal/status", async (OracleReadiness oracle, CancellationToken cancellationToken) =>
{
    var connection = await oracle.CheckConnectionAsync(cancellationToken);
    return Results.Ok(new
    {
        module = "legal",
        mode = "discovery",
        oracleConfigured = oracle.IsConfigured,
        oracleConnected = connection.IsConnected,
        oracleSchema = connection.Schema,
        connectionError = connection.Error,
        dataAccessEnabled = connection.IsConnected,
        message = connection.IsConnected
            ? "Oracle is connected and legal case queries are enabled in read-only mode."
            : "Oracle connection is unavailable."
    });
});
app.MapGet("/api/legal/cases", async (string? q, int? limit, OracleLegalCaseReader cases, CancellationToken cancellationToken) =>
    Results.Ok(await cases.SearchAsync(q, limit ?? 200, cancellationToken)));
app.MapGet("/api/legal/cases/{*id}", async (string id, OracleLegalCaseReader cases, CancellationToken cancellationToken) =>
{
    var legalCase = await cases.FindAsync(id, cancellationToken);
    return legalCase is null ? Results.NotFound() : Results.Ok(legalCase);
});
app.MapGet("/api/legal/sessions", async (OracleLegalCaseReader reader, CancellationToken ct) => Results.Ok(await reader.SessionsAsync(ct)));
app.MapGet("/api/legal/objections", async (OracleLegalCaseReader reader, CancellationToken ct) => Results.Ok(await reader.ObjectionsAsync(ct)));
app.MapGet("/api/legal/orders", async (OracleLegalCaseReader reader, CancellationToken ct) => Results.Ok(await reader.OrdersAsync(ct)));
app.MapGet("/api/legal/executions", async (OracleLegalCaseReader reader, CancellationToken ct) => Results.Ok(await reader.ExecutionsAsync(ct)));
app.MapGet("/api/legal/lawyers", async (OracleLegalCaseReader reader, CancellationToken ct) => Results.Ok(await reader.LawyersAsync(ct)));
app.MapGet("/api/legal/documents", async (OracleLegalCaseReader reader, CancellationToken ct) => Results.Ok(await reader.DocumentsAsync(ct)));

app.MapGet("/api/stock/warehouses", async (decimal? companyNo, decimal? branchNo, string? q, int? limit, OracleStockReader stock, CancellationToken ct) =>
    Results.Ok(await stock.WarehousesAsync(companyNo, branchNo, q, limit ?? 200, ct)));
app.MapGet("/api/stock/items", async (string? q, decimal? companyNo, decimal? branchNo, int? limit, OracleStockReader stock, CancellationToken ct) =>
    Results.Ok(await stock.ItemsAsync(q, companyNo, branchNo, limit ?? 200, ct)));
app.MapGet("/api/stock/item-groups", async (decimal? companyNo, decimal? branchNo, int? limit, OracleStockReader stock, CancellationToken ct) =>
    Results.Ok(await stock.ItemGroupsAsync(companyNo, branchNo, limit ?? 200, ct)));
app.MapGet("/api/stock/units", async (OracleStockReader stock, CancellationToken ct) => Results.Ok(await stock.UnitsAsync(ct)));
app.MapGet("/api/stock/movement-types", async (OracleStockReader stock, CancellationToken ct) => Results.Ok(await stock.MovementTypesAsync(ct)));
app.MapGet("/api/stock/centers", async (decimal? companyNo, decimal? branchNo, int? limit, OracleStockReader stock, CancellationToken ct) =>
    Results.Ok(await stock.CentersAsync(companyNo, branchNo, limit ?? 200, ct)));
app.MapGet("/api/stock/locations", async (decimal? companyNo, decimal? branchNo, decimal? storeNo, string? mainAccount, int? limit, OracleStockReader stock, CancellationToken ct) =>
    Results.Ok(await stock.LocationsAsync(companyNo, branchNo, storeNo, mainAccount, limit ?? 200, ct)));
app.MapGet("/api/stock/balances", async (decimal? companyNo, decimal? branchNo, decimal? storeNo, string? q, int? limit, OracleStockReader stock, CancellationToken ct) =>
    Results.Ok(await stock.BalancesAsync(companyNo, branchNo, storeNo, q, limit ?? 200, ct)));
app.MapGet("/api/stock/location-balances", async (decimal? companyNo, decimal? branchNo, decimal? storeNo, string? q, int? limit, OracleStockReader stock, CancellationToken ct) =>
    Results.Ok(await stock.LocationBalancesAsync(companyNo, branchNo, storeNo, q, limit ?? 200, ct)));
app.MapGet("/api/stock/movements", async (decimal? companyNo, decimal? branchNo, decimal? storeNo, decimal? itemNo, decimal? movementType, DateTime? from, DateTime? to, string? q, int? limit, OracleStockReader stock, CancellationToken ct) =>
    Results.Ok(await stock.MovementsAsync(companyNo, branchNo, storeNo, itemNo, movementType, from, to, q, limit ?? 200, ct)));
app.MapGet("/api/stock/returns", async (decimal? companyNo, decimal? branchNo, decimal? storeNo, decimal? itemNo, DateTime? from, DateTime? to, string? q, int? limit, OracleStockReader stock, CancellationToken ct) =>
    Results.Ok(await stock.MovementsAsync(companyNo, branchNo, storeNo, itemNo, 3, from, to, q, limit ?? 200, ct)));

app.Run();
