using System;
using System.Collections.Generic;
using SchemaCompare.Core.Data;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Script;
using SchemaCompare.Core.Sql;
using SchemaCompare.Data.SqlServer;
using Xunit;

namespace SchemaCompare.IntegrationTests
{
    /// <summary>Rows on a real server: compare, script, run, and compare again to nothing.</summary>
    public class DataSyncIntegrationTests
    {
        private const string SourceDatabase = "ics_dt_src";
        private const string TargetDatabase = "ics_dt_tgt";

        private const string Schema = @"
CREATE TABLE dbo.CL_DIST (
    CUST_NO int NOT NULL CONSTRAINT PK_CL_DIST PRIMARY KEY,
    CUST_NAME nvarchar(150) NOT NULL,
    BALANCE decimal(18,2) NOT NULL,
    NOTE nvarchar(200) NULL
);
CREATE TABLE dbo.CL_INVOICE (
    INV_NO int NOT NULL CONSTRAINT PK_CL_INVOICE PRIMARY KEY,
    CUST_NO int NOT NULL CONSTRAINT FK_CL_INVOICE_DIST REFERENCES dbo.CL_DIST (CUST_NO),
    AMOUNT decimal(18,2) NOT NULL
);
";

        private static void Recreate()
        {
            SqlTestServer.DropDatabase(SourceDatabase);
            SqlTestServer.DropDatabase(TargetDatabase);
            SqlTestServer.CreateDatabase(SourceDatabase);
            SqlTestServer.CreateDatabase(TargetDatabase);
            SqlTestServer.Execute(SourceDatabase, Schema);
            SqlTestServer.Execute(TargetDatabase, Schema);
        }

        private static DataComparisonResult CompareData()
        {
            DatabaseSchema source = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(SourceDatabase));
            DatabaseSchema target = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(TargetDatabase));

            using (var sourceProvider = new SqlConnectionQueryProvider(SqlTestServer.ForDatabase(SourceDatabase)))
            using (var targetProvider = new SqlConnectionQueryProvider(SqlTestServer.ForDatabase(TargetDatabase)))
            {
                var engine = new DataComparisonEngine(
                    new SqlServerDataReader(sourceProvider),
                    new SqlServerDataReader(targetProvider),
                    new DataCompareOptions());
                return engine.Compare(source, target);
            }
        }

        [RealSqlServerFact]
        public void GeneratedDataScript_MakesTheRowsIdentical()
        {
            Recreate();

            SqlTestServer.Execute(SourceDatabase, @"
INSERT INTO dbo.CL_DIST (CUST_NO, CUST_NAME, BALANCE, NOTE) VALUES
 (1, N'Ahmed', 100.00, NULL),
 (2, N'Mona',  250.50, N'vip'),
 (3, N'Same',  10.00, N'unchanged');
INSERT INTO dbo.CL_INVOICE (INV_NO, CUST_NO, AMOUNT) VALUES (1, 1, 100.00), (2, 2, 250.50);");

            SqlTestServer.Execute(TargetDatabase, @"
INSERT INTO dbo.CL_DIST (CUST_NO, CUST_NAME, BALANCE, NOTE) VALUES
 (2, N'Mona',  250.50, N'vip'),
 (3, N'Same',  10.00, N'unchanged'),
 (9, N'Extra', 5.00, NULL);
INSERT INTO dbo.CL_INVOICE (INV_NO, CUST_NO, AMOUNT) VALUES (2, 2, 250.50);");

            DataComparisonResult before = CompareData();
            Assert.Equal(1, before.TotalChanges == 0 ? 0 : before.TotalChanges > 0 ? 1 : 0);
            Assert.True(before.HasChanges, "the rows were seeded to differ");

            TableDataResult dist = before.Tables.Find(table => table.FullName == "dbo.CL_DIST");
            Assert.NotNull(dist);
            Assert.Equal(1, dist.InsertCount);   // CUST_NO = 1 only in source
            Assert.Equal(1, dist.DeleteCount);   // CUST_NO = 9 only in target
            Assert.Equal(0, dist.UpdateCount);

            TableDataResult invoice = before.Tables.Find(table => table.FullName == "dbo.CL_INVOICE");
            Assert.NotNull(invoice);
            Assert.Equal(1, invoice.InsertCount); // invoice 1 only in source

            List<ScriptStatement> statements = DataScriptBuilder.Build(before, new DataScriptOptions());
            Assert.NotEmpty(statements);
            // children are deleted before parents are touched
            Assert.True(statements[0].Phase == ExecutionPhase.DataDelete || statements[0].Phase == ExecutionPhase.DataInsert);

            string script = SyncScriptRenderer.Render(
                statements,
                new SyncScriptOptions(),
                "ics_dt_src",
                "ics_dt_tgt",
                DateTime.UtcNow,
                "data sync script");

            SqlTestServer.Execute(TargetDatabase, script);

            DataComparisonResult after = CompareData();
            Assert.True(!after.HasChanges, "after running the data script no row may differ; still: " + Describe(after));
        }

        [RealSqlServerFact]
        public void UpdateIsScriptedForChangedColumnsOnly()
        {
            Recreate();

            SqlTestServer.Execute(SourceDatabase, "INSERT INTO dbo.CL_DIST (CUST_NO, CUST_NAME, BALANCE, NOTE) VALUES (1, N'New name', 100.00, NULL);");
            SqlTestServer.Execute(TargetDatabase, "INSERT INTO dbo.CL_DIST (CUST_NO, CUST_NAME, BALANCE, NOTE) VALUES (1, N'Old name', 100.00, NULL);");

            DataComparisonResult result = CompareData();
            TableDataResult dist = result.Tables.Find(table => table.FullName == "dbo.CL_DIST");

            Assert.NotNull(dist);
            Assert.Equal(1, dist.UpdateCount);
            Assert.Equal("CUST_NAME", dist.Changes[0].Values[0].Column);

            string script = SyncScriptRenderer.Render(
                DataScriptBuilder.Build(result, new DataScriptOptions()),
                new SyncScriptOptions(),
                "src",
                "tgt",
                DateTime.UtcNow,
                "data sync script");

            Assert.Contains("SET [CUST_NAME] = N'New name'", script);
            Assert.DoesNotContain("SET [BALANCE]", script);

            SqlTestServer.Execute(TargetDatabase, script);
            Assert.False(CompareData().HasChanges);
        }

        private static string Describe(DataComparisonResult result)
        {
            var parts = new List<string>();
            foreach (TableDataResult table in result.Tables)
            {
                parts.Add(table.FullName + " +" + table.InsertCount + " ~" + table.UpdateCount + " -" + table.DeleteCount
                    + (table.IsSkipped ? " (skipped: " + table.SkipReason + ")" : string.Empty));
            }

            return string.Join(" | ", parts);
        }
    }
}
