using Oracle.ManagedDataAccess.Client;

namespace ERP.Infrastructure.LegacyOracle;

/// <summary>
/// Reports whether the legacy Oracle database is configured and reachable.
/// </summary>
public sealed class OracleReadiness(IOracleConnectionFactory connections)
{
    public bool IsConfigured => connections.IsConfigured;

    public async Task<OracleConnectionStatus> CheckConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            return new(false, null, "Oracle connection string is not configured.");

        try
        {
            await using var connection = connections.Create();
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = "select sys_context('USERENV', 'CURRENT_SCHEMA') from dual";
            var schema = Convert.ToString(await command.ExecuteScalarAsync(cancellationToken));

            return new(true, schema, null);
        }
        catch (OracleException exception)
        {
            return new(false, null, $"ORA-{exception.Number}");
        }
    }
}

public sealed record OracleConnectionStatus(bool IsConnected, string? Schema, string? Error);
