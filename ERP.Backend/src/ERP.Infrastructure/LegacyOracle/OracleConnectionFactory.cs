using Oracle.ManagedDataAccess.Client;

namespace ERP.Infrastructure.LegacyOracle;

public sealed class OracleConnectionFactory(OracleConnectionOptions value) : IOracleConnectionFactory
{
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(value.Host) && value.Port > 0 &&
        !string.IsNullOrWhiteSpace(value.ServiceName) &&
        !string.IsNullOrWhiteSpace(value.UserName) &&
        !string.IsNullOrWhiteSpace(value.Password);

    public OracleConnection Create()
    {
        if (!IsConfigured)
            throw new InvalidOperationException("Oracle Host, ServiceName, UserName, and Password must be configured through user-secrets or environment variables.");

        var descriptor = $"(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={value.Host})(PORT={value.Port}))(CONNECT_DATA=(SERVICE_NAME={value.ServiceName})))";
        var builder = new OracleConnectionStringBuilder
        {
            UserID = value.UserName,
            Password = value.Password,
            DataSource = descriptor,
            ConnectionTimeout = 10
        };
        return new OracleConnection(builder.ConnectionString);
    }
}
