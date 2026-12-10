using System;
using Xunit;

namespace SchemaCompare.IntegrationTests
{
    /// <summary>
    /// A fact that only runs when a real SQL Server is configured. Without the environment variable
    /// the test is reported as skipped with the reason, never as a pass, so a green run means the
    /// server really was exercised.
    /// </summary>
    public sealed class RealSqlServerFactAttribute : FactAttribute
    {
        public const string EnvironmentVariable = "ICS_SQL_CONNECTION";

        public RealSqlServerFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(SqlTestServer.ConnectionString))
            {
                Skip = "Set " + EnvironmentVariable + " to a SQL Server connection string (user id + password, any database) to run the real-server tests.";
            }
        }
    }
}
