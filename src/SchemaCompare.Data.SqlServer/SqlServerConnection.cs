using System;
using SchemaCompare.Core.Sql;

namespace SchemaCompare.Data.SqlServer
{
    /// <summary>The "Test connection" button: try the settings, then explain the result.</summary>
    public static class SqlServerConnection
    {
        public static ConnectionTestResult Test(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return ConnectionTestResult.Fail(ConnectionFailureKind.Network, "No server was given.");
            }

            try
            {
                using (var provider = new SqlConnectionQueryProvider(connectionString, 15))
                {
                    provider.Query("SELECT @@SERVERNAME AS ServerName, DB_NAME() AS DatabaseName, SUSER_SNAME() AS LoginName;");
                }

                return ConnectionTestResult.Ok("Connection succeeded.");
            }
            catch (Exception exception)
            {
                return SqlConnectionDiagnostics.Diagnose(exception);
            }
        }

        public static ConnectionTestResult Test(
            string server,
            string database,
            bool integratedSecurity,
            string userName,
            string password)
        {
            if (string.IsNullOrWhiteSpace(server))
            {
                return ConnectionTestResult.Fail(ConnectionFailureKind.Network, "Enter the server name first.");
            }

            if (!integratedSecurity && string.IsNullOrWhiteSpace(userName))
            {
                return ConnectionTestResult.Fail(ConnectionFailureKind.Login, "Enter the user name, or choose Windows authentication.");
            }

            string connectionString = SqlConnectionQueryProvider.BuildConnectionString(
                server,
                database,
                integratedSecurity,
                userName,
                password);

            return Test(connectionString);
        }
    }
}
