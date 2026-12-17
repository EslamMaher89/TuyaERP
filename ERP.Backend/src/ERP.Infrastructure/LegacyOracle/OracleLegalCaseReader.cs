using Oracle.ManagedDataAccess.Client;
using System.Text;

namespace ERP.Infrastructure.LegacyOracle;

public sealed class OracleLegalCaseReader(IOracleConnectionFactory connections)
{
    private const string Owner = "TUYA_ERP_ADMIN";

    public async Task<IReadOnlyList<OracleLegalCase>> SearchAsync(string? query, int limit, CancellationToken cancellationToken)
    {
        const string sql = """
            select * from (
              select m.COMPANY_NO, m.BRANCH_NO, m.MSLSL, m.QUIDA_NO, m.KIND_QUID, m.DATA_DEAA,
                     m.DESC_LAWSUIT, m.KHASM_NAME, m.DATE_SESSION, m.CIRCLE,
                     (select listagg(l.LAWER_NAME, '، ') within group (order by l.LAWER_NAME)
                        from TUYA_ERP_ADMIN.LAWER_LAWSUIT ll
                        join TUYA_ERP_ADMIN.LAWER l on l.COMPANY_NO=ll.COMPANY_NO
                          and l.BRANCH_NO=ll.BRANCH_NO and l.LAWER_NO=ll.LAWER_NO
                       where ll.COMPANY_NO=m.COMPANY_NO and ll.BRANCH_NO=m.BRANCH_NO
                         and ll.MSLSL=m.MSLSL and ll.QUIDA_NO=m.QUIDA_NO
                         and (ll.KIND_QUID=m.KIND_QUID or ll.KIND_QUID is null)) as LAWER_NAME,
                     m.MOIZ_ARC
              from TUYA_ERP_ADMIN.LAWSUIT_MSTER m
              where (:query is null
                 or upper(QUIDA_NO) like upper(:pattern)
                 or upper(DESC_LAWSUIT) like upper(:pattern)
                 or upper(KHASM_NAME) like upper(:pattern))
              order by DATA_DEAA desc nulls last, MSLSL desc
            ) where rownum <= :limit
            """;

        await using var connection = connections.Create();
        await connection.OpenAsync(cancellationToken);
        await using var command = new OracleCommand(sql, connection) { BindByName = true };
        AddParameter(command, "query", string.IsNullOrWhiteSpace(query) ? DBNull.Value : query.Trim());
        AddParameter(command, "pattern", string.IsNullOrWhiteSpace(query) ? DBNull.Value : $"%{query.Trim()}%");
        AddParameter(command, "limit", Math.Clamp(limit, 1, 500));

        var cases = new List<OracleLegalCase>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) cases.Add(MapCase(reader));
        return cases;
    }

    public async Task<OracleLegalCase?> FindAsync(string id, CancellationToken cancellationToken)
    {
        if (!TryParseId(id, out var company, out var branch, out var serial, out var kind, out var caseNumber)) return null;

        var sql = $"""
            select m.COMPANY_NO, m.BRANCH_NO, m.MSLSL, m.QUIDA_NO, m.KIND_QUID, m.DATA_DEAA,
                   m.DESC_LAWSUIT, m.KHASM_NAME, m.DATE_SESSION, m.CIRCLE,
                   (select listagg(l.LAWER_NAME, '، ') within group (order by l.LAWER_NAME)
                      from {Owner}.LAWER_LAWSUIT ll
                      join {Owner}.LAWER l on l.COMPANY_NO=ll.COMPANY_NO
                        and l.BRANCH_NO=ll.BRANCH_NO and l.LAWER_NO=ll.LAWER_NO
                     where ll.COMPANY_NO=m.COMPANY_NO and ll.BRANCH_NO=m.BRANCH_NO
                       and ll.MSLSL=m.MSLSL and ll.QUIDA_NO=m.QUIDA_NO
                       and (ll.KIND_QUID=m.KIND_QUID or ll.KIND_QUID is null)) as LAWER_NAME,
                   m.MOIZ_ARC
            from {Owner}.LAWSUIT_MSTER m
            where m.COMPANY_NO = :company and m.BRANCH_NO = :branch and m.MSLSL = :serial
              and m.KIND_QUID = :kind and m.QUIDA_NO = :caseNumber
            """;
        await using var connection = connections.Create();
        await connection.OpenAsync(cancellationToken);
        await using var command = new OracleCommand(sql, connection) { BindByName = true };
        AddParameter(command, "company", company);
        AddParameter(command, "branch", branch);
        AddParameter(command, "serial", serial);
        AddParameter(command, "kind", kind);
        AddParameter(command, "caseNumber", caseNumber);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? MapCase(reader) : null;
    }

    public async Task<IReadOnlyList<OracleLegalSession>> SessionsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            select * from (select l.COMPANY_NO, l.BRANCH_NO, s.MSLSL, s.QUIDA_NO, l.KIND_QUID,
              nvl(s.DATE_NEXT, s.DATE_SESSION), s.CIRCLE_NO, s.HAPPEN, s.LAWER_NAME, s.MOIZ
              from TUYA_ERP_ADMIN.SESSION_1 s join TUYA_ERP_ADMIN.LAWSUIT_MSTER l
                on l.COMPANY_NO=s.COMPANY_NO and l.BRANCH_NO=s.BRANCH_NO and l.MSLSL=s.MSLSL and l.QUIDA_NO=s.QUIDA_NO
              order by nvl(s.DATE_NEXT, s.DATE_SESSION) desc nulls last)
            where rownum <= 500
            """;
        await using var connection = connections.Create(); await connection.OpenAsync(cancellationToken);
        await using var command = new OracleCommand(sql, connection); await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<OracleLegalSession>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(new(
            BuildId(reader.GetDecimal(0), reader.GetDecimal(1), reader.GetDecimal(2), reader.GetDecimal(4), reader.GetString(3)),
            reader.GetString(3), reader.IsDBNull(5) ? DateTime.MinValue : reader.GetDateTime(5),
            reader.IsDBNull(6) ? null : reader.GetString(6), reader.IsDBNull(7) ? null : reader.GetString(7),
            reader.IsDBNull(8) ? null : reader.GetString(8), reader.IsDBNull(9) ? null : reader.GetDecimal(9)));
        return rows;
    }

    public async Task<IReadOnlyList<OracleLegalObjection>> ObjectionsAsync(CancellationToken cancellationToken)
    {
        const string sql = "select l.COMPANY_NO, l.BRANCH_NO, d.MSLSL, d.QUIDA_NO, l.KIND_QUID, d.RKM_DISCORD, d.NAME_DISCORD, d.NOTE from TUYA_ERP_ADMIN.DISCORD d join TUYA_ERP_ADMIN.LAWSUIT_MSTER l on l.COMPANY_NO=d.COMPANY_NO and l.BRANCH_NO=d.BRANCH_NO and l.MSLSL=d.MSLSL and l.QUIDA_NO=d.QUIDA_NO where rownum <= 500";
        await using var connection = connections.Create(); await connection.OpenAsync(cancellationToken);
        await using var command = new OracleCommand(sql, connection); await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<OracleLegalObjection>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(new(reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetDecimal(5)),
            BuildId(reader.GetDecimal(0), reader.GetDecimal(1), reader.GetDecimal(2), reader.GetDecimal(4), reader.GetString(3)),
            reader.GetString(3), reader.IsDBNull(6) ? null : reader.GetString(6), reader.IsDBNull(7) ? null : reader.GetString(7)));
        return rows;
    }

    public async Task<IReadOnlyList<OracleLegalOrder>> OrdersAsync(CancellationToken cancellationToken)
    {
        const string sql = "select l.COMPANY_NO, l.BRANCH_NO, c.MSLSL, c.QUIDA_NO, l.KIND_QUID, c.MSLSL_COMAND, c.COMMAND, c.DATE_COMMEND, c.NOTE from TUYA_ERP_ADMIN.COMMAND c join TUYA_ERP_ADMIN.LAWSUIT_MSTER l on l.COMPANY_NO=c.COMPANY_NO and l.BRANCH_NO=c.BRANCH_NO and l.MSLSL=c.MSLSL and l.QUIDA_NO=c.QUIDA_NO where rownum <= 500 order by c.DATE_COMMEND desc nulls last";
        await using var connection = connections.Create(); await connection.OpenAsync(cancellationToken);
        await using var command = new OracleCommand(sql, connection); await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<OracleLegalOrder>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(new(reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetDecimal(5)),
            BuildId(reader.GetDecimal(0), reader.GetDecimal(1), reader.GetDecimal(2), reader.GetDecimal(4), reader.GetString(3)), reader.GetString(3),
            reader.IsDBNull(6) ? null : reader.GetString(6), reader.IsDBNull(7) ? null : reader.GetDateTime(7), reader.IsDBNull(8) ? null : reader.GetString(8)));
        return rows;
    }

    public async Task<IReadOnlyList<OracleLegalExecution>> ExecutionsAsync(CancellationToken cancellationToken)
    {
        const string sql = "select l.COMPANY_NO, l.BRANCH_NO, e.MSLSL, e.QUIDA_NO, l.KIND_QUID, e.DATE_EXECUTION, e.TEXT_EXECTION from TUYA_ERP_ADMIN.EXECUITION e join TUYA_ERP_ADMIN.LAWSUIT_MSTER l on l.COMPANY_NO=e.COMPANY_NO and l.BRANCH_NO=e.BRANCH_NO and l.MSLSL=e.MSLSL and l.QUIDA_NO=e.QUIDA_NO where rownum <= 500 order by e.DATE_EXECUTION desc nulls last";
        await using var connection = connections.Create(); await connection.OpenAsync(cancellationToken);
        await using var command = new OracleCommand(sql, connection); await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<OracleLegalExecution>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(new(
            BuildId(reader.GetDecimal(0), reader.GetDecimal(1), reader.GetDecimal(2), reader.GetDecimal(4), reader.GetString(3)), reader.GetString(3),
            reader.IsDBNull(5) ? null : reader.GetDateTime(5), reader.IsDBNull(6) ? null : reader.GetString(6)));
        return rows;
    }

    public async Task<IReadOnlyList<OracleLegalLawyer>> LawyersAsync(CancellationToken cancellationToken)
    {
        const string sql = "select LAWER_NO, LAWER_NAME, JOB, ADERSS, STAT_LAWER from TUYA_ERP_ADMIN.LAWER where LAWER_NAME is not null and rownum <= 500 order by LAWER_NAME";
        await using var connection = connections.Create(); await connection.OpenAsync(cancellationToken);
        await using var command = new OracleCommand(sql, connection); await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<OracleLegalLawyer>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(new(reader.IsDBNull(0) ? 0 : reader.GetDecimal(0), reader.GetString(1),
            reader.IsDBNull(2) ? null : reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetDecimal(4)));
        return rows;
    }

    public async Task<IReadOnlyList<OracleLegalDocument>> DocumentsAsync(CancellationToken cancellationToken)
    {
        const string sql = "select l.COMPANY_NO, l.BRANCH_NO, d.MSLSL, d.QUIDA_NO, l.KIND_QUID, d.MSLSL_DOC, d.DATE_SESSION, d.DOCUMENT, d.MOIZ from TUYA_ERP_ADMIN.DOCUMENT d join TUYA_ERP_ADMIN.LAWSUIT_MSTER l on l.COMPANY_NO=d.COMPANY_NO and l.BRANCH_NO=d.BRANCH_NO and l.MSLSL=d.MSLSL and l.QUIDA_NO=d.QUIDA_NO where rownum <= 500 order by d.DATE_SESSION desc nulls last";
        await using var connection = connections.Create(); await connection.OpenAsync(cancellationToken);
        await using var command = new OracleCommand(sql, connection); await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<OracleLegalDocument>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(new(reader.IsDBNull(5) ? 0 : reader.GetDecimal(5),
            BuildId(reader.GetDecimal(0), reader.GetDecimal(1), reader.GetDecimal(2), reader.GetDecimal(4), reader.GetString(3)), reader.GetString(3),
            reader.IsDBNull(6) ? null : reader.GetDateTime(6), reader.IsDBNull(7) ? null : reader.GetString(7), reader.IsDBNull(8) ? null : reader.GetDecimal(8)));
        return rows;
    }

    private static OracleLegalCase MapCase(OracleDataReader reader)
    {
        var company = reader.GetDecimal(0);
        var branch = reader.GetDecimal(1);
        var serial = reader.GetDecimal(2);
        var caseNumber = reader.GetString(3);
        var kind = reader.GetDecimal(4);
        var filedAt = reader.IsDBNull(5) ? DateTime.MinValue : reader.GetDateTime(5);
        var description = reader.IsDBNull(6) ? null : reader.GetString(6);
        var opponent = reader.IsDBNull(7) ? null : reader.GetString(7);
        DateTime? nextSession = reader.IsDBNull(8) ? null : reader.GetDateTime(8);
        var circle = reader.IsDBNull(9) ? null : reader.GetString(9);
        var lawyer = reader.IsDBNull(10) ? null : reader.GetString(10);
        var archived = !reader.IsDBNull(11) && reader.GetDecimal(11) != 0;
        return new(BuildId(company, branch, serial, kind, caseNumber), caseNumber, company, branch, serial, kind,
            filedAt, description, opponent, nextSession, circle, lawyer, archived);
    }

    private static void AddParameter(OracleCommand command, string name, object value) =>
        command.Parameters.Add(new OracleParameter(name, value));

    private static string BuildId(decimal company, decimal branch, decimal serial, decimal kind, string caseNumber) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join('|', company, branch, serial, kind, caseNumber)))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool TryParseId(string id, out decimal company, out decimal branch, out decimal serial, out decimal kind, out string caseNumber)
    {
        company = branch = serial = kind = 0;
        string decoded;
        try
        {
            var base64 = id.Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
            decoded = Encoding.UTF8.GetString(Convert.FromBase64String(base64));
        }
        catch (FormatException)
        {
            caseNumber = string.Empty;
            return false;
        }
        var parts = decoded.Split('|', 5);
        caseNumber = parts.Length == 5 ? parts[4] : string.Empty;
        return parts.Length == 5 && decimal.TryParse(parts[0], out company) && decimal.TryParse(parts[1], out branch)
            && decimal.TryParse(parts[2], out serial) && decimal.TryParse(parts[3], out kind);
    }
}

public sealed record OracleLegalCase(string Id, string CaseNumber, decimal CompanyNumber, decimal BranchNumber,
    decimal SerialNumber, decimal KindCode, DateTime FiledAt, string? Description, string? OpponentName,
    DateTime? NextSessionOn, string? Circle, string? LawyerName, bool IsArchived);
public sealed record OracleLegalSession(string CaseId, string CaseNumber, DateTime SessionOn, string? Circle, string? Agenda, string? LawyerName, decimal? Mode);
public sealed record OracleLegalObjection(int Number, string CaseId, string CaseNumber, string? Name, string? Note);
public sealed record OracleLegalOrder(int Number, string CaseId, string CaseNumber, string? Name, DateTime? IssuedOn, string? Note);
public sealed record OracleLegalExecution(string CaseId, string CaseNumber, DateTime? RecordedOn, string? Description);
public sealed record OracleLegalLawyer(decimal Number, string Name, string? Job, string? Address, decimal? StatusCode);
public sealed record OracleLegalDocument(decimal Number, string CaseId, string CaseNumber, DateTime? AddedOn, string? Name, decimal? Mode);
