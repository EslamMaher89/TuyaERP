namespace ERP.Infrastructure.LegacyOracle;

public sealed class OracleConnectionOptions
{
    public const string SectionName = "Oracle";
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 1521;
    public string ServiceName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
