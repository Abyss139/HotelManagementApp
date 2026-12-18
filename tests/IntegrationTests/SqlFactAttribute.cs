namespace IntegrationTests;

public sealed class SqlFactAttribute : FactAttribute
{
    public SqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEST_SQL_SERVER")))
            Skip = "Set TEST_SQL_SERVER to a test SQL Server instance (Windows authentication).";
    }
}
