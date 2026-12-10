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
    /// The apply pipeline itself (ScriptApplier + SqlScriptExecutor) against a real server: a good
    /// script must land and leave the two databases identical, a bad one must change nothing.
    /// </summary>
    public class ApplyIntegrationTests
    {
        private const string SourceDatabase = "ics_ap_src";
        private const string TargetDatabase = "ics_ap_tgt";

        private const string SourceSchema = @"
CREATE TABLE dbo.CL_ITEM (
    ITEM_NO int NOT NULL CONSTRAINT PK_CL_ITEM PRIMARY KEY,
    ITEM_NAME nvarchar(120) NOT NULL,
    PRICE decimal(18,2) NOT NULL
);
CREATE INDEX IX_CL_ITEM_NAME ON dbo.CL_ITEM (ITEM_NAME);
GO
CREATE PROCEDURE dbo.sp_Items AS SELECT ITEM_NO, ITEM_NAME FROM dbo.CL_ITEM;
";
        private const string TargetSchema = @"
CREATE TABLE dbo.CL_ITEM (
    ITEM_NO int NOT NULL CONSTRAINT PK_CL_ITEM PRIMARY KEY,
    ITEM_NAME nvarchar(60) NOT NULL
);
";

        private static void Recreate()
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

        private static List<ScriptStatement> Script()
        {
            DatabaseSchema target = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(TargetDatabase));
            return new SyncScriptGenerator(SyncScriptOptions.ForTargetVersion(target.ProductVersion)).Generate(Compare());
        }

        [RealSqlServerFact]
        public void Apply_Commits_AndLeavesNoDifferences()
        {
            Recreate();
            List<ScriptStatement> statements = Script();
            Assert.NotEmpty(statements);

            using (var executor = new SqlScriptExecutor(SqlTestServer.ForDatabase(TargetDatabase)))
            {
                ApplyResult result = new ScriptApplier(executor).Apply(statements);
                Assert.True(result.Success, result.Error);
                Assert.False(result.RolledBack);
                Assert.Equal(statements.Count, result.ExecutedCount);
            }

            Assert.False(Compare().HasChanges, "after a successful apply the databases must match");
        }

        [RealSqlServerFact]
        public void Apply_RollsBackEverything_WhenAStatementFails()
        {
            Recreate();
            List<ScriptStatement> statements = Script();
            Assert.True(statements.Count >= 2);

            // Break the last statement so the ones before it have already run inside the transaction.
            statements[statements.Count - 1].Sql = "SELECT * FROM dbo.TableThatDoesNotExist;";

            using (var executor = new SqlScriptExecutor(SqlTestServer.ForDatabase(TargetDatabase)))
            {
                ApplyResult result = new ScriptApplier(executor).Apply(statements);
                Assert.False(result.Success);
                Assert.True(result.RolledBack);
                Assert.NotNull(result.Error);
            }

            // The target must be exactly as it was: the extra column and the index must be gone again.
            object columns = SqlTestServer.Scalar(
                TargetDatabase,
                "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.CL_ITEM') AND name = 'PRICE';");
            Assert.Equal(0, Convert.ToInt32(columns));

            object indexes = SqlTestServer.Scalar(
                TargetDatabase,
                "SELECT COUNT(*) FROM sys.indexes WHERE name = 'IX_CL_ITEM_NAME';");
            Assert.Equal(0, Convert.ToInt32(indexes));

            Assert.True(Compare().HasChanges, "the failed run must not have changed the target");
        }

        [RealSqlServerFact]
        public void RollbackScript_TakesTheTargetBackToWhereItWas()
        {
            Recreate();

            // What the target looks like before anything runs.
            DatabaseSchema before = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(TargetDatabase));

            List<ScriptStatement> forward = Script();
            using (var executor = new SqlScriptExecutor(SqlTestServer.ForDatabase(TargetDatabase)))
            {
                ApplyResult applied = new ScriptApplier(executor).Apply(forward);
                Assert.True(applied.Success, applied.Error);
            }

            Assert.False(Compare().HasChanges, "the forward script must land first");

            // The rollback script is the same comparison with the two sides swapped: it turns the
            // current (source-shaped) target back into the shape it had before the apply.
            DatabaseSchema afterApply = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(TargetDatabase));
            SchemaComparisonResult rollbackComparison = new SchemaComparer(new ComparisonOptions()).Compare(before, afterApply);
            List<ScriptStatement> rollback = new SyncScriptGenerator(
                SyncScriptOptions.ForTargetVersion(afterApply.ProductVersion)).Generate(rollbackComparison);
            Assert.NotEmpty(rollback);

            using (var executor = new SqlScriptExecutor(SqlTestServer.ForDatabase(TargetDatabase)))
            {
                ApplyResult undone = new ScriptApplier(executor).Apply(rollback);
                Assert.True(undone.Success, undone.Error);
            }

            DatabaseSchema restored = SqlServerSchemaSource.ReadSchema(SqlTestServer.ForDatabase(TargetDatabase));
            SchemaComparisonResult difference = new SchemaComparer(new ComparisonOptions()).Compare(before, restored);
            Assert.False(difference.HasChanges, "the rollback script must restore the original target exactly");

            object priceColumn = SqlTestServer.Scalar(
                TargetDatabase,
                "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.CL_ITEM') AND name = 'PRICE';");
            Assert.Equal(0, Convert.ToInt32(priceColumn));
        }

    }
}
