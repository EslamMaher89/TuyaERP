using Oracle.ManagedDataAccess.Client;

namespace ERP.Infrastructure.LegacyOracle;

public interface IOracleConnectionFactory
{
    bool IsConfigured { get; }
    OracleConnection Create();
}
