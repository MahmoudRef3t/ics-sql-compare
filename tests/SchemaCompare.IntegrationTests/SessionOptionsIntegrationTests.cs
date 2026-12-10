using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.SqlClient;
using SchemaCompare.Core.Model;
using SchemaCompare.Data.SqlServer;
using Xunit;

namespace SchemaCompare.IntegrationTests
{
    /// <summary>
    /// Mahmoud's ACCOUNT database has an indexed view and an index on a computed column, and the app
    /// failed there with "SELECT failed because the following SET options have incorrect settings:
    /// 'ARITHABORT'". These tests build that same shape on the real server and check that every
    /// connection the app opens carries the full set of options SQL Server asks for.
    /// </summary>
    public class SessionOptionsIntegrationTests
    {
        private const string Database = "ics_it_indexed_view";

        private static void CreateTrickyDatabase()
        {
            SqlTestServer.DropDatabase(Database);
            SqlTestServer.CreateDatabase(Database);
            SqlTestServer.Execute(Database, @"
CREATE TABLE dbo.Account
(
    Id      int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Account PRIMARY KEY,
    Name    nvarchar(50) NOT NULL,
    Debit   decimal(18,2) NOT NULL,
    Credit  decimal(18,2) NOT NULL,
    Balance AS (Debit - Credit) PERSISTED
);
GO
CREATE INDEX IX_Account_Balance ON dbo.Account(Balance);
GO
CREATE INDEX IX_Account_Name ON dbo.Account(Name) WHERE Name IS NOT NULL;
GO
CREATE VIEW dbo.vw_AccountTotals WITH SCHEMABINDING
AS
    SELECT a.Id AS AccountId, SUM(a.Balance) AS TotalBalance, COUNT_BIG(*) AS [RowCnt]
    FROM dbo.Account AS a
    GROUP BY a.Id;
GO
CREATE UNIQUE CLUSTERED INDEX IX_vw_AccountTotals ON dbo.vw_AccountTotals(AccountId);
GO
INSERT INTO dbo.Account (Name, Debit, Credit) VALUES (N'Cash', 100.00, 20.00);
");
        }

        /// <summary>
        /// No server needed: the connection setup must always carry the whole set SQL Server asks for.
        /// </summary>
        [Fact]
        public void SessionScript_ContainsEveryOptionSqlServerAsksFor()
        {
            string script = SqlSessionOptions.Script;
            Assert.Contains("SET ARITHABORT ON", script, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("SET ANSI_NULLS ON", script, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("SET QUOTED_IDENTIFIER ON", script, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("SET ANSI_PADDING ON", script, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("SET ANSI_WARNINGS ON", script, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("SET CONCAT_NULL_YIELDS_NULL ON", script, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("SET NUMERIC_ROUNDABORT OFF", script, StringComparison.OrdinalIgnoreCase);
        }

        [RealSqlServerFact]
        public void Provider_TurnsOnTheIndexedViewSetOptions()
        {
            CreateTrickyDatabase();

            using (var provider = new SqlConnectionQueryProvider(SqlTestServer.ForDatabase(Database)))
            {
                IReadOnlyList<IDictionary<string, object>> rows = provider.Query(
                    "SELECT SESSIONPROPERTY('ARITHABORT') AS ArithAbort," +
                    " SESSIONPROPERTY('ANSI_NULLS') AS AnsiNulls," +
                    " SESSIONPROPERTY('QUOTED_IDENTIFIER') AS QuotedIdentifier," +
                    " SESSIONPROPERTY('ANSI_PADDING') AS AnsiPadding," +
                    " SESSIONPROPERTY('ANSI_WARNINGS') AS AnsiWarnings," +
                    " SESSIONPROPERTY('CONCAT_NULL_YIELDS_NULL') AS ConcatNullYieldsNull," +
                    " SESSIONPROPERTY('NUMERIC_ROUNDABORT') AS NumericRoundAbort;");

                IDictionary<string, object> row = rows.Single();
                Assert.Equal(1, Convert.ToInt32(row["ArithAbort"]));
                Assert.Equal(1, Convert.ToInt32(row["AnsiNulls"]));
                Assert.Equal(1, Convert.ToInt32(row["QuotedIdentifier"]));
                Assert.Equal(1, Convert.ToInt32(row["AnsiPadding"]));
                Assert.Equal(1, Convert.ToInt32(row["AnsiWarnings"]));
                Assert.Equal(1, Convert.ToInt32(row["ConcatNullYieldsNull"]));
                Assert.Equal(0, Convert.ToInt32(row["NumericRoundAbort"]));
            }
        }

        [RealSqlServerFact]
        public void SchemaAndRows_ReadFromADatabaseWithAnIndexedView()
        {
            CreateTrickyDatabase();

            DatabaseSchema schema = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(Database));

            TableSchema account = schema.Tables.Single(table => table.Name == "Account");
            Assert.Contains(account.Columns, column => column.Name == "Balance" && column.IsComputed);
            Assert.Contains(account.Indexes, index => index.Name == "IX_Account_Balance");

            using (var provider = new SqlConnectionQueryProvider(SqlTestServer.ForDatabase(Database)))
            {
                IReadOnlyList<IDictionary<string, object>> totals = provider.Query("SELECT * FROM dbo.vw_AccountTotals;");
                IDictionary<string, object> row = totals.Single();
                Assert.Equal(80.00m, Convert.ToDecimal(row["TotalBalance"]));
            }
        }

        [RealSqlServerFact]
        public void ScriptExecutor_RunsInsideTheSameSetOptions()
        {
            CreateTrickyDatabase();

            using (var executor = new SqlScriptExecutor(SqlTestServer.ForDatabase(Database)))
            {
                executor.Begin();
                executor.Execute("INSERT INTO dbo.Account (Name, Debit, Credit) VALUES (N'Bank', 50.00, 10.00);");
                executor.Execute("UPDATE dbo.Account SET Debit = Debit + 5.00 WHERE Name = N'Bank';");
                executor.Commit();
            }

            object balance = SqlTestServer.Scalar(Database, "SELECT Balance FROM dbo.Account WHERE Name = N'Bank';");
            Assert.Equal(45.00m, Convert.ToDecimal(balance));
        }
    }
}
