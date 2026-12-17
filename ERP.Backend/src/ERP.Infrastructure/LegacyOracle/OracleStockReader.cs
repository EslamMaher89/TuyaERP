using Oracle.ManagedDataAccess.Client;

namespace ERP.Infrastructure.LegacyOracle;

/// <summary>Read-only access to the stock Forms data exposed by Oracle.</summary>
public sealed class OracleStockReader(IOracleConnectionFactory connections)
{
    private const string Owner = "TUYA_ERP_ADMIN";

    public async Task<IReadOnlyList<StockWarehouse>> WarehousesAsync(decimal? companyNo, decimal? branchNo, string? query, int limit, CancellationToken ct)
    {
        const string sql = """
            select * from (
              select s.COMP_NO, s.BRANCH, s.MAIN_ACC, s.STOR_NO, s.STOR_NAME, s.KEEPER_NAME
              from TUYA_ERP_ADMIN.B_STORS s
              where (:companyNo is null or s.COMP_NO=:companyNo)
                and (:branchNo is null or s.BRANCH=:branchNo)
                and (:query is null or upper(s.STOR_NAME) like upper(:pattern) or to_char(s.STOR_NO) like :pattern)
              order by s.COMP_NO, s.BRANCH, s.STOR_NO
            ) where rownum <= :limit
            """;
        await using var connection = connections.Create(); await connection.OpenAsync(ct);
        await using var command = new OracleCommand(sql, connection) { BindByName = true };
        AddDecimal(command, "companyNo", companyNo); AddDecimal(command, "branchNo", branchNo);
        AddString(command, "query", NullIfWhiteSpace(query)); AddString(command, "pattern", Pattern(query)); AddLimit(command, limit);
        var rows = new List<StockWarehouse>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) rows.Add(new(Decimal(reader, 0), Decimal(reader, 1), Text(reader, 2), Decimal(reader, 3), Text(reader, 4), NullableText(reader, 5)));
        return rows;
    }

    public async Task<IReadOnlyList<StockItem>> ItemsAsync(string? query, decimal? companyNo, decimal? branchNo, int limit, CancellationToken ct)
    {
        const string sql = """
            select * from (
              select i.COMPANY_NO, i.BRANCH_NO, i.MAIN_GROUP, i.ITEM_NO, i.FLAG, i.ITEM_NAME,
                     i.UNIT_CODE, u.UNIT_NAME, i.CURRENT_QUNTILT, i.HIGH_LEV, i.LOW_LEV,
                     i.DEMAND_LEV, i.CURRENT_VAL, i.FIRST_QTY, i.FIRST_VAL, i.EXPIRE_DATE
              from TUYA_ERP_ADMIN.A_ITEMS i
              left join TUYA_ERP_ADMIN.C_UNIT_CS u on u.UNIT_CODE=i.UNIT_CODE
              where (:companyNo is null or i.COMPANY_NO=:companyNo)
                and (:branchNo is null or i.BRANCH_NO=:branchNo)
                and (:query is null or upper(i.ITEM_NAME) like upper(:pattern) or to_char(i.ITEM_NO) like :pattern)
              order by i.ITEM_NAME, i.ITEM_NO
            ) where rownum <= :limit
            """;
        await using var connection = connections.Create(); await connection.OpenAsync(ct);
        await using var command = new OracleCommand(sql, connection) { BindByName = true };
        AddDecimal(command, "companyNo", companyNo); AddDecimal(command, "branchNo", branchNo);
        AddString(command, "query", NullIfWhiteSpace(query)); AddString(command, "pattern", Pattern(query)); AddLimit(command, limit);
        var rows = new List<StockItem>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) rows.Add(new(
            Decimal(reader, 0), Decimal(reader, 1), Text(reader, 2), Decimal(reader, 3), Decimal(reader, 4), Text(reader, 5),
            NullableText(reader, 6), NullableText(reader, 7), NullableDecimal(reader, 8), NullableDecimal(reader, 9),
            NullableDecimal(reader, 10), NullableDecimal(reader, 11), NullableDecimal(reader, 12), NullableDecimal(reader, 13),
            NullableDecimal(reader, 14), NullableDate(reader, 15)));
        return rows;
    }

    public async Task<IReadOnlyList<StockItemGroup>> ItemGroupsAsync(decimal? companyNo, decimal? branchNo, int limit, CancellationToken ct)
    {
        const string sql = """
            select * from (
              select COMPANY_NO, BRANCH_NO, MAIN_GROUP, MAIN_GROUP_C_ITEM_G, MAIN_NAME
              from TUYA_ERP_ADMIN.C_ITEM_GS
              where (:companyNo is null or COMPANY_NO=:companyNo) and (:branchNo is null or BRANCH_NO=:branchNo)
              order by COMPANY_NO, BRANCH_NO, MAIN_GROUP
            ) where rownum <= :limit
            """;
        await using var connection = connections.Create(); await connection.OpenAsync(ct);
        await using var command = new OracleCommand(sql, connection) { BindByName = true };
        AddDecimal(command, "companyNo", companyNo); AddDecimal(command, "branchNo", branchNo); AddLimit(command, limit);
        var rows = new List<StockItemGroup>(); await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) rows.Add(new(Decimal(reader, 0), Decimal(reader, 1), Text(reader, 2), NullableText(reader, 3), NullableText(reader, 4)));
        return rows;
    }

    public async Task<IReadOnlyList<StockUnit>> UnitsAsync(CancellationToken ct)
    {
        const string sql = "select UNIT_CODE, UNIT_NAME from TUYA_ERP_ADMIN.C_UNIT_CS order by UNIT_NAME";
        await using var connection = connections.Create(); await connection.OpenAsync(ct);
        await using var command = new OracleCommand(sql, connection); var rows = new List<StockUnit>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) rows.Add(new(Text(reader, 0), Text(reader, 1)));
        return rows;
    }

    public async Task<IReadOnlyList<StockMovementType>> MovementTypesAsync(CancellationToken ct)
    {
        const string sql = "select MOVE_C, min(MOVE_NAME), min(MOV_TYPE) from TUYA_ERP_ADMIN.C_MOVES group by MOVE_C order by MOVE_C";
        await using var connection = connections.Create(); await connection.OpenAsync(ct);
        await using var command = new OracleCommand(sql, connection); var rows = new List<StockMovementType>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) rows.Add(new(Decimal(reader, 0), NullableText(reader, 1), NullableDecimal(reader, 2)));
        return rows;
    }

    public async Task<IReadOnlyList<StockCenter>> CentersAsync(decimal? companyNo, decimal? branchNo, int limit, CancellationToken ct)
    {
        const string sql = """
            select * from (
              select COMP_NO, BRANCH, CNETER_NO, CENTER_NAME, CENTER_TYPE, CENTER_MOM, CENTER_ANS
              from TUYA_ERP_ADMIN.G_CENTER
              where (:companyNo is null or COMP_NO=:companyNo) and (:branchNo is null or BRANCH=:branchNo)
              order by COMP_NO, BRANCH, CNETER_NO
            ) where rownum <= :limit
            """;
        await using var connection = connections.Create(); await connection.OpenAsync(ct);
        await using var command = new OracleCommand(sql, connection) { BindByName = true };
        AddDecimal(command, "companyNo", companyNo); AddDecimal(command, "branchNo", branchNo); AddLimit(command, limit);
        var rows = new List<StockCenter>(); await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) rows.Add(new(Decimal(reader, 0), Decimal(reader, 1), Decimal(reader, 2), Text(reader, 3), NullableDecimal(reader, 4), NullableDecimal(reader, 5), NullableDecimal(reader, 6)));
        return rows;
    }

    public async Task<IReadOnlyList<StockLocation>> LocationsAsync(decimal? companyNo, decimal? branchNo, decimal? storeNo, string? mainAccount, int limit, CancellationToken ct)
    {
        const string sql = """
            select * from (
              select COMP_NO, BRANCH, STOR_NO, MAIN_ACC, LOC_NO, LOC_NAME, BUILDING, R_OW, SHELF, CELL, CAPACITY
              from TUYA_ERP_ADMIN.STOR_LOC
              where (:companyNo is null or COMP_NO=:companyNo) and (:branchNo is null or BRANCH=:branchNo)
                and (:storeNo is null or STOR_NO=:storeNo) and (:mainAccount is null or MAIN_ACC=:mainAccount)
              order by COMP_NO, BRANCH, STOR_NO, LOC_NO
            ) where rownum <= :limit
            """;
        await using var connection = connections.Create(); await connection.OpenAsync(ct);
        await using var command = new OracleCommand(sql, connection) { BindByName = true };
        AddDecimal(command, "companyNo", companyNo); AddDecimal(command, "branchNo", branchNo); AddDecimal(command, "storeNo", storeNo);
        AddString(command, "mainAccount", NullIfWhiteSpace(mainAccount)); AddLimit(command, limit);
        var rows = new List<StockLocation>(); await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) rows.Add(new(Decimal(reader, 0), Decimal(reader, 1), Decimal(reader, 2), Text(reader, 3), Text(reader, 4), NullableText(reader, 5), NullableText(reader, 6), NullableText(reader, 7), NullableText(reader, 8), NullableText(reader, 9), NullableDecimal(reader, 10)));
        return rows;
    }

    public async Task<IReadOnlyList<StockBalance>> BalancesAsync(decimal? companyNo, decimal? branchNo, decimal? storeNo, string? query, int limit, CancellationToken ct)
    {
        const string sql = """
            select * from (
              select b.COMP_NO, b.BRANCH, b.STOR_NO, s.STOR_NAME, b.MAIN_ACC, b.MAIN_GROUP,
                     b.ITEM_NO, b.FLAG, i.ITEM_NAME, b.UNIT_CODE, u.UNIT_NAME,
                     b.QTY_BAL, b.VAL_BAL, b.CURR_PRICE, b.QTY_FRST_A, b.FIRST_FETRA
              from TUYA_ERP_ADMIN.B_FRST_BALS b
              left join TUYA_ERP_ADMIN.B_STORS s on s.COMP_NO=b.COMP_NO and s.BRANCH=b.BRANCH and s.STOR_NO=b.STOR_NO and s.MAIN_ACC=b.MAIN_ACC
              left join TUYA_ERP_ADMIN.A_ITEMS i on i.COMPANY_NO=b.COMP_NO and i.BRANCH_NO=b.BRANCH and i.MAIN_GROUP=b.MAIN_GROUP and i.ITEM_NO=b.ITEM_NO and i.FLAG=b.FLAG
              left join TUYA_ERP_ADMIN.C_UNIT_CS u on u.UNIT_CODE=b.UNIT_CODE
              where (:companyNo is null or b.COMP_NO=:companyNo) and (:branchNo is null or b.BRANCH=:branchNo)
                and (:storeNo is null or b.STOR_NO=:storeNo)
                and (:query is null or upper(i.ITEM_NAME) like upper(:pattern) or to_char(b.ITEM_NO) like :pattern or upper(s.STOR_NAME) like upper(:pattern))
              order by b.COMP_NO, b.BRANCH, b.STOR_NO, i.ITEM_NAME, b.ITEM_NO
            ) where rownum <= :limit
            """;
        await using var connection = connections.Create(); await connection.OpenAsync(ct);
        await using var command = new OracleCommand(sql, connection) { BindByName = true };
        AddDecimal(command, "companyNo", companyNo); AddDecimal(command, "branchNo", branchNo); AddDecimal(command, "storeNo", storeNo);
        AddString(command, "query", NullIfWhiteSpace(query)); AddString(command, "pattern", Pattern(query)); AddLimit(command, limit);
        var rows = new List<StockBalance>(); await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) rows.Add(new(Decimal(reader, 0), Decimal(reader, 1), Decimal(reader, 2), NullableText(reader, 3), Text(reader, 4), Text(reader, 5), Decimal(reader, 6), Decimal(reader, 7), NullableText(reader, 8), NullableText(reader, 9), NullableText(reader, 10), NullableDecimal(reader, 11), NullableDecimal(reader, 12), NullableDecimal(reader, 13), NullableDecimal(reader, 14), NullableDecimal(reader, 15)));
        return rows;
    }

    public async Task<IReadOnlyList<StockLocationBalance>> LocationBalancesAsync(decimal? companyNo, decimal? branchNo, decimal? storeNo, string? query, int limit, CancellationToken ct)
    {
        const string sql = """
            select * from (
              select b.COMP_NO, b.BRANCH, b.STOR_NO, s.STOR_NAME, b.MAIN_ACC, b.LOC_NO, l.LOC_NAME,
                     b.MAIN_GROUP, b.ITEM_NO, b.FLAG, i.ITEM_NAME, b.UNIT_CODE, u.UNIT_NAME, b.QTY_BAL, b.VAL_BAL
              from TUYA_ERP_ADMIN.B_FRST_BALS_LOC b
              left join TUYA_ERP_ADMIN.B_STORS s on s.COMP_NO=b.COMP_NO and s.BRANCH=b.BRANCH and s.STOR_NO=b.STOR_NO and s.MAIN_ACC=b.MAIN_ACC
              left join TUYA_ERP_ADMIN.STOR_LOC l on l.COMP_NO=b.COMP_NO and l.BRANCH=b.BRANCH and l.STOR_NO=b.STOR_NO and l.MAIN_ACC=b.MAIN_ACC and l.LOC_NO=b.LOC_NO
              left join TUYA_ERP_ADMIN.A_ITEMS i on i.COMPANY_NO=b.COMP_NO and i.BRANCH_NO=b.BRANCH and i.MAIN_GROUP=b.MAIN_GROUP and i.ITEM_NO=b.ITEM_NO and i.FLAG=b.FLAG
              left join TUYA_ERP_ADMIN.C_UNIT_CS u on u.UNIT_CODE=b.UNIT_CODE
              where (:companyNo is null or b.COMP_NO=:companyNo) and (:branchNo is null or b.BRANCH=:branchNo)
                and (:storeNo is null or b.STOR_NO=:storeNo)
                and (:query is null or upper(i.ITEM_NAME) like upper(:pattern) or to_char(b.ITEM_NO) like :pattern or upper(l.LOC_NAME) like upper(:pattern))
              order by b.COMP_NO, b.BRANCH, b.STOR_NO, b.LOC_NO, i.ITEM_NAME
            ) where rownum <= :limit
            """;
        await using var connection = connections.Create(); await connection.OpenAsync(ct);
        await using var command = new OracleCommand(sql, connection) { BindByName = true };
        AddDecimal(command, "companyNo", companyNo); AddDecimal(command, "branchNo", branchNo); AddDecimal(command, "storeNo", storeNo);
        AddString(command, "query", NullIfWhiteSpace(query)); AddString(command, "pattern", Pattern(query)); AddLimit(command, limit);
        var rows = new List<StockLocationBalance>(); await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) rows.Add(new(Decimal(reader, 0), Decimal(reader, 1), Decimal(reader, 2), NullableText(reader, 3), Text(reader, 4), Text(reader, 5), NullableText(reader, 6), Text(reader, 7), Decimal(reader, 8), Decimal(reader, 9), NullableText(reader, 10), NullableText(reader, 11), NullableText(reader, 12), NullableDecimal(reader, 13), NullableDecimal(reader, 14)));
        return rows;
    }

    public async Task<IReadOnlyList<StockMovement>> MovementsAsync(decimal? companyNo, decimal? branchNo, decimal? storeNo, decimal? itemNo, decimal? movementType, DateTime? from, DateTime? to, string? query, int limit, CancellationToken ct)
    {
        const string sql = """
            select * from (
              select d.COMP_NO, d.BRANCH, d.STOR_NO, s.STOR_NAME, d.MAIN_ACC, d.MOS_NO, d.DATE_MOS, d.MOVE_C,
                     c.MOVE_NAME, c.MOV_TYPE, d.MOSLSL, d.MAIN_GROUP, d.ITEM_NO, i.ITEM_NAME, d.FLAG,
                     d.UNIT_CODE, u.UNIT_NAME, d.QTY_MOVE, d.VAL_MOVE, d.PRICE_MOVE,
                     d.QTY_BAL_B, d.QTY_BAL_A, d.STOR_NO2, h.ORG_DOC_NO, h.ORG_DOC_DATE,
                     h.SUPP_NO, h.EMP_TO, h.EMP_FROM, h.ENTRY_DATE, h.ENTRY_USER
              from TUYA_ERP_ADMIN.B_MOV_DETS d
              left join TUYA_ERP_ADMIN.B__MOVE_HEADS h on h.COMP_NO=d.COMP_NO and h.BRANCH=d.BRANCH
                and h.STOR_NO=d.STOR_NO and h.MAIN_ACC=d.MAIN_ACC and h.MOS_NO=d.MOS_NO
                and h.DATE_MOS=d.DATE_MOS and h.MOVE_C=d.MOVE_C
              left join (select MOVE_C, min(MOVE_NAME) MOVE_NAME, min(MOV_TYPE) MOV_TYPE from TUYA_ERP_ADMIN.C_MOVES group by MOVE_C) c on c.MOVE_C=d.MOVE_C
              left join TUYA_ERP_ADMIN.B_STORS s on s.COMP_NO=d.COMP_NO and s.BRANCH=d.BRANCH and s.STOR_NO=d.STOR_NO and s.MAIN_ACC=d.MAIN_ACC
              left join TUYA_ERP_ADMIN.A_ITEMS i on i.COMPANY_NO=d.COMP_NO and i.BRANCH_NO=d.BRANCH and i.MAIN_GROUP=d.MAIN_GROUP and i.ITEM_NO=d.ITEM_NO and i.FLAG=d.FLAG
              left join TUYA_ERP_ADMIN.C_UNIT_CS u on u.UNIT_CODE=d.UNIT_CODE
              where (:companyNo is null or d.COMP_NO=:companyNo) and (:branchNo is null or d.BRANCH=:branchNo)
                and (:storeNo is null or d.STOR_NO=:storeNo) and (:itemNo is null or d.ITEM_NO=:itemNo)
                and (:movementType is null or c.MOV_TYPE=:movementType)
                and (:fromDate is null or d.DATE_MOS>=:fromDate) and (:toDate is null or d.DATE_MOS<:toDate+1)
                and (:query is null or upper(i.ITEM_NAME) like upper(:pattern) or upper(c.MOVE_NAME) like upper(:pattern)
                     or to_char(d.MOS_NO) like :pattern or to_char(d.ITEM_NO) like :pattern)
              order by d.DATE_MOS desc, d.MOS_NO desc, d.MOSLSL
            ) where rownum <= :limit
            """;
        await using var connection = connections.Create(); await connection.OpenAsync(ct);
        await using var command = new OracleCommand(sql, connection) { BindByName = true };
        AddDecimal(command, "companyNo", companyNo); AddDecimal(command, "branchNo", branchNo); AddDecimal(command, "storeNo", storeNo);
        AddDecimal(command, "itemNo", itemNo); AddDecimal(command, "movementType", movementType);
        AddDate(command, "fromDate", from); AddDate(command, "toDate", to);
        AddString(command, "query", NullIfWhiteSpace(query)); AddString(command, "pattern", Pattern(query)); AddLimit(command, limit);
        var rows = new List<StockMovement>(); await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) rows.Add(new(
            Decimal(reader, 0), Decimal(reader, 1), Decimal(reader, 2), NullableText(reader, 3), Text(reader, 4), Decimal(reader, 5), Date(reader, 6),
            Decimal(reader, 7), NullableText(reader, 8), NullableDecimal(reader, 9), Decimal(reader, 10), Text(reader, 11), Decimal(reader, 12),
            NullableText(reader, 13), Decimal(reader, 14), NullableText(reader, 15), NullableText(reader, 16), NullableDecimal(reader, 17),
            NullableDecimal(reader, 18), NullableDecimal(reader, 19), NullableDecimal(reader, 20), NullableDecimal(reader, 21), NullableDecimal(reader, 22),
            NullableText(reader, 23), NullableDate(reader, 24), NullableDecimal(reader, 25), NullableDecimal(reader, 26), NullableDecimal(reader, 27),
            NullableDate(reader, 28), NullableText(reader, 29)));
        return rows;
    }

    private static void AddDecimal(OracleCommand command, string name, decimal? value) =>
        command.Parameters.Add(name, OracleDbType.Decimal).Value = value.HasValue ? value.Value : DBNull.Value;
    private static void AddString(OracleCommand command, string name, string? value) =>
        command.Parameters.Add(name, OracleDbType.Varchar2).Value = value is null ? DBNull.Value : value;
    private static void AddDate(OracleCommand command, string name, DateTime? value) =>
        command.Parameters.Add(name, OracleDbType.Date).Value = value.HasValue ? value.Value : DBNull.Value;
    private static void AddLimit(OracleCommand command, int value) =>
        command.Parameters.Add("limit", OracleDbType.Int32).Value = Math.Clamp(value, 1, 500);
    private static string? NullIfWhiteSpace(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? Pattern(string? value) => string.IsNullOrWhiteSpace(value) ? null : $"%{value.Trim()}%";
    private static decimal Decimal(OracleDataReader reader, int index) => Convert.ToDecimal(reader.GetValue(index));
    private static decimal? NullableDecimal(OracleDataReader reader, int index) => reader.IsDBNull(index) ? null : Convert.ToDecimal(reader.GetValue(index));
    private static string Text(OracleDataReader reader, int index) => Convert.ToString(reader.GetValue(index)) ?? string.Empty;
    private static string? NullableText(OracleDataReader reader, int index) => reader.IsDBNull(index) ? null : Convert.ToString(reader.GetValue(index));
    private static DateTime Date(OracleDataReader reader, int index) => reader.GetDateTime(index);
    private static DateTime? NullableDate(OracleDataReader reader, int index) => reader.IsDBNull(index) ? null : reader.GetDateTime(index);
}

public sealed record StockWarehouse(decimal CompanyNo, decimal BranchNo, string MainAccount, decimal StoreNo, string StoreName, string? KeeperName);
public sealed record StockItem(decimal CompanyNo, decimal BranchNo, string MainGroup, decimal ItemNo, decimal Flag, string Name, string? UnitCode, string? UnitName, decimal? CurrentQuantity, decimal? HighLevel, decimal? LowLevel, decimal? DemandLevel, decimal? CurrentValue, decimal? FirstQuantity, decimal? FirstValue, DateTime? ExpiresOn);
public sealed record StockItemGroup(decimal CompanyNo, decimal BranchNo, string Code, string? ParentCode, string? Name);
public sealed record StockUnit(string Code, string Name);
public sealed record StockMovementType(decimal Code, string? Name, decimal? Type);
public sealed record StockCenter(decimal CompanyNo, decimal BranchNo, decimal Number, string Name, decimal? Type, decimal? Mode, decimal? Analysis);
public sealed record StockLocation(decimal CompanyNo, decimal BranchNo, decimal StoreNo, string MainAccount, string Code, string? Name, string? Building, string? Row, string? Shelf, string? Cell, decimal? Capacity);
public sealed record StockBalance(decimal CompanyNo, decimal BranchNo, decimal StoreNo, string? StoreName, string MainAccount, string MainGroup, decimal ItemNo, decimal Flag, string? ItemName, string? UnitCode, string? UnitName, decimal? Quantity, decimal? Value, decimal? AveragePrice, decimal? OpeningQuantity, decimal? OpeningValue);
public sealed record StockLocationBalance(decimal CompanyNo, decimal BranchNo, decimal StoreNo, string? StoreName, string MainAccount, string LocationCode, string? LocationName, string MainGroup, decimal ItemNo, decimal Flag, string? ItemName, string? UnitCode, string? UnitName, decimal? Quantity, decimal? Value);
public sealed record StockMovement(decimal CompanyNo, decimal BranchNo, decimal StoreNo, string? StoreName, string MainAccount, decimal Number, DateTime Date, decimal MovementCode, string? MovementName, decimal? MovementType, decimal LineNumber, string MainGroup, decimal ItemNo, string? ItemName, decimal Flag, string? UnitCode, string? UnitName, decimal? Quantity, decimal? Value, decimal? Price, decimal? BalanceBefore, decimal? BalanceAfter, decimal? DestinationStoreNo, string? SourceDocumentNo, DateTime? SourceDocumentDate, decimal? SupplierNo, decimal? EmployeeTo, decimal? EmployeeFrom, DateTime? EnteredOn, string? EnteredBy);
