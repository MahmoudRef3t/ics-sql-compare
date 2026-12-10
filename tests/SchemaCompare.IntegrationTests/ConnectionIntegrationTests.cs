using System.Collections.Generic;
using SchemaCompare.Core.Sql;
using SchemaCompare.Data.SqlServer;
using Xunit;

namespace SchemaCompare.IntegrationTests
{
    public class ConnectionIntegrationTests
    {
        [RealSqlServerFact]
        public void Test_OnAWorkingConnection_Succeeds()
        {
            ConnectionTestResult result = SqlServerConnection.Test(SqlTestServer.ConnectionString);

            Assert.True(result.Success, result.Message);
            Assert.Equal(ConnectionFailureKind.None, result.Kind);
        }

        [RealSqlServerFact]
        public void Test_WithAWrongPassword_ReportsALoginFailure()
        {
            var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(SqlTestServer.ConnectionString)
            {
                Password = "definitely-not-the-password",
                TrustServerCertificate = true
            };

            ConnectionTestResult result = SqlServerConnection.Test(builder.ConnectionString);

            Assert.False(result.Success);
            Assert.Equal(ConnectionFailureKind.Login, result.Kind);
            Assert.Contains("login", result.Message, System.StringComparison.OrdinalIgnoreCase);
        }

        [RealSqlServerFact]
        public void ListDatabases_FindsTheTestDatabases()
        {
            SqlTestServer.CreateDatabase("ics_it_listed");

            string error;
            List<string> databases = SqlConnectionDiagnostics.ListDatabases(SqlTestServer.ConnectionString, out error);

            Assert.Null(error);
            Assert.Contains("ics_it_listed", databases);
            Assert.Contains("master", databases);
        }
    }
}
