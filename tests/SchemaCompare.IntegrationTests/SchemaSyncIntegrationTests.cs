using System;
using System.Collections.Generic;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Script;
using SchemaCompare.Data.SqlServer;
using Xunit;

namespace SchemaCompare.IntegrationTests
{
    /// <summary>
    /// The proof that matters: two real databases on a real SQL Server, a real diff, the generated
    /// script executed on the target, and a second comparison that must come back empty.
    /// </summary>
    public class SchemaSyncIntegrationTests
    {
        private const string SourceDatabase = "ics_it_src";
        private const string TargetDatabase = "ics_it_tgt";

        private const string SourceSchema = @"
CREATE TABLE dbo.CL_DIST (
    CUST_NO int NOT NULL,
    CUST_NAME nvarchar(150) NOT NULL,
    PHONE varchar(20) NULL,
    BALANCE decimal(18,2) NOT NULL,
    CREATED_AT datetime2(7) NOT NULL CONSTRAINT DF_CL_DIST_CREATED DEFAULT (sysutcdatetime()),
    CONSTRAINT PK_CL_DIST PRIMARY KEY CLUSTERED (CUST_NO),
    CONSTRAINT CK_CL_DIST_BALANCE CHECK (BALANCE >= 0)
);
CREATE NONCLUSTERED INDEX IX_CL_DIST_NAME ON dbo.CL_DIST (CUST_NAME) INCLUDE (BALANCE);
CREATE TABLE dbo.CL_INVOICE (
    INV_NO int NOT NULL CONSTRAINT PK_CL_INVOICE PRIMARY KEY,
    CUST_NO int NOT NULL,
    AMOUNT decimal(18,2) NOT NULL,
    CONSTRAINT FK_CL_INVOICE_DIST FOREIGN KEY (CUST_NO) REFERENCES dbo.CL_DIST (CUST_NO)
);
CREATE TABLE dbo.CL_AUDIT (
    AUDIT_ID int NOT NULL IDENTITY(1,1) CONSTRAINT PK_CL_AUDIT PRIMARY KEY,
    CUST_NO int NOT NULL,
    NOTE nvarchar(200) NULL
);
GO
CREATE VIEW dbo.vw_CustomerBalance AS
SELECT CUST_NO, CUST_NAME, BALANCE FROM dbo.CL_DIST;
GO
CREATE PROCEDURE dbo.sp_GetDistList
AS
SELECT CUST_NO, CUST_NAME FROM dbo.CL_DIST ORDER BY CUST_NO;
GO
CREATE FUNCTION dbo.fn_DistCount() RETURNS int
AS
BEGIN
    RETURN (SELECT COUNT(*) FROM dbo.CL_DIST);
END
GO
CREATE TRIGGER dbo.tr_CL_DIST_Audit ON dbo.CL_DIST AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.CL_AUDIT (CUST_NO, NOTE) SELECT CUST_NO, N'updated' FROM inserted;
END
GO
CREATE SEQUENCE dbo.seq_Invoice AS int START WITH 100 INCREMENT BY 1;
";

        private const string TargetSchema = @"
CREATE TABLE dbo.CL_DIST (
    CUST_NO int NOT NULL,
    CUST_NAME nvarchar(100) NOT NULL,
    BALANCE decimal(12,2) NOT NULL,
    CREATED_AT datetime2(7) NOT NULL,
    CONSTRAINT PK_CL_DIST PRIMARY KEY CLUSTERED (CUST_NO)
);
CREATE NONCLUSTERED INDEX IX_CL_DIST_OLD ON dbo.CL_DIST (CUST_NO);
CREATE TABLE dbo.CL_INVOICE (
    INV_NO int NOT NULL CONSTRAINT PK_CL_INVOICE PRIMARY KEY,
    CUST_NO int NOT NULL,
    AMOUNT decimal(18,2) NOT NULL
);
CREATE TABLE dbo.CL_AUDIT (
    AUDIT_ID int NOT NULL IDENTITY(1,1) CONSTRAINT PK_CL_AUDIT PRIMARY KEY,
    CUST_NO int NOT NULL,
    NOTE nvarchar(200) NULL
);
GO
CREATE VIEW dbo.vw_CustomerBalance AS
SELECT CUST_NO, CUST_NAME FROM dbo.CL_DIST;
";

        private static void RecreateDatabases()
        {
            SqlTestServer.DropDatabase(SourceDatabase);
            SqlTestServer.DropDatabase(TargetDatabase);
            SqlTestServer.CreateDatabase(SourceDatabase);
            SqlTestServer.CreateDatabase(TargetDatabase);
            SqlTestServer.Execute(SourceDatabase, SourceSchema);
            SqlTestServer.Execute(TargetDatabase, TargetSchema);
        }

        private static SchemaComparisonResult Compare()
        {
            DatabaseSchema source = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(SourceDatabase));
            DatabaseSchema target = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(TargetDatabase));
            return new SchemaComparer(new ComparisonOptions()).Compare(source, target);
        }

        [RealSqlServerFact]
        public void GeneratedScript_TurnsTheTargetIntoTheSource()
        {
            RecreateDatabases();

            SchemaComparisonResult before = Compare();
            Assert.True(before.HasChanges, "the two databases were built to differ, so the comparison must find changes");

            DatabaseSchema target = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(TargetDatabase));
            List<ScriptStatement> statements = new SyncScriptGenerator(
                SyncScriptOptions.ForTargetVersion(target.ProductVersion)).Generate(before);

            Assert.NotEmpty(statements);
            string script = SyncScriptRenderer.Render(
                statements,
                SyncScriptOptions.ForTargetVersion(target.ProductVersion),
                "ics_it_src",
                "ics_it_tgt",
                DateTime.UtcNow);

            Assert.Contains("PHONE", script);
            Assert.Contains("DROP INDEX [IX_CL_DIST_OLD]", script);
            Assert.Contains("sp_GetDistList", script);
            Assert.Contains("seq_Invoice", script);

            SqlTestServer.Execute(TargetDatabase, script);

            SchemaComparisonResult after = Compare();
            Assert.True(
                !after.HasChanges,
                "after running the generated script the two databases must match, but these differences remain: "
                + Describe(after));
        }

        [RealSqlServerFact]
        public void ReaderAndComparer_SeeEveryObjectKind()
        {
            RecreateDatabases();

            DatabaseSchema source = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(SourceDatabase));

            Assert.Contains(source.Tables, table => table.Name == "CL_DIST");
            Assert.Contains(source.Tables, table => table.Name == "CL_INVOICE" && table.ForeignKeys.Count == 1);
            Assert.Contains(source.Tables, table => table.Name == "CL_DIST"
                && table.Columns.Exists(column => column.Name == "CREATED_AT" && column.HasDefault));
            Assert.Contains(source.Tables, table => table.Name == "CL_DIST"
                && table.CheckConstraints.Count == 1);
            Assert.Contains(source.ProgrammableObjects, item => item.Name == "vw_CustomerBalance");
            Assert.Contains(source.ProgrammableObjects, item => item.Name == "sp_GetDistList");
            Assert.Contains(source.ProgrammableObjects, item => item.Name == "fn_DistCount");
            Assert.Contains(source.ProgrammableObjects, item => item.Name == "tr_CL_DIST_Audit");
            Assert.Contains(source.Sequences, item => item.Name == "seq_Invoice");
        }

        [RealSqlServerFact]
        public void DroppingTheExtraIndexAndColumn_IsScriptedAsDestructive()
        {
            RecreateDatabases();

            SchemaComparisonResult result = Compare();
            DatabaseSchema target = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(TargetDatabase));
            List<ScriptStatement> statements = new SyncScriptGenerator(SyncScriptOptions.ForTargetVersion(target.ProductVersion)).Generate(result);

            Assert.Contains(statements, statement => statement.Sql.Contains("DROP INDEX [IX_CL_DIST_OLD]") && statement.IsDestructive);
        }

        private static string Describe(SchemaComparisonResult result)
        {
            var parts = new List<string>();
            foreach (ObjectDifference difference in result.Differences)
            {
                if (difference.Kind == DifferenceKind.Identical)
                {
                    continue;
                }

                var details = new List<string>();
                foreach (ChangeDetail detail in difference.Details)
                {
                    details.Add(detail.Scope + " " + detail.Name + " " + detail.Property + " '" + detail.SourceValue + "' vs '" + detail.TargetValue + "'");
                }

                parts.Add(difference.Key.Kind + " " + difference.Key.FullName + " [" + difference.Kind + "]: " + string.Join("; ", details));
            }

            return string.Join(" | ", parts);
        }
    }
}
