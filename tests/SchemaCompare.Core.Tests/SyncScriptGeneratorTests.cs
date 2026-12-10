using System;
using System.Collections.Generic;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Script;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class SyncScriptGeneratorTests
    {
        private static SchemaComparisonResult Compare(DatabaseSchema source, DatabaseSchema target)
        {
            return new SchemaComparer().Compare(source, target);
        }

        private static List<ScriptStatement> Generate(SchemaComparisonResult result, SyncScriptOptions options = null)
        {
            return new SyncScriptGenerator(options).Generate(result);
        }

        [Fact]
        public void AddedColumn_ProducesAlterTableAdd()
        {
            DatabaseSchema source = Sample.Database(Sample.Table(
                "CL_DIST",
                Sample.Column("CUST_NO", "int", 4, false, 1),
                Sample.Column("PHONE", "varchar", 20, true, 2)));
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int", 4, false, 1)));

            List<ScriptStatement> statements = Generate(Compare(source, target));

            ScriptStatement statement = statements.Find(s => s.Sql.Contains("ADD [PHONE]"));
            Assert.NotNull(statement);
            Assert.Equal(ExecutionPhase.AlterTables, statement.Phase);
            Assert.Equal("ALTER TABLE [dbo].[CL_DIST] ADD [PHONE] varchar(20) NULL;", statement.Sql);
        }

        [Fact]
        public void WidenedColumn_ProducesAlterColumn()
        {
            DatabaseSchema source = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NAME", "nvarchar", 300)));
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NAME", "nvarchar", 200)));

            List<ScriptStatement> statements = Generate(Compare(source, target));

            ScriptStatement statement = statements.Find(s => s.Sql.Contains("ALTER COLUMN"));
            Assert.NotNull(statement);
            Assert.Equal("ALTER TABLE [dbo].[CL_DIST] ALTER COLUMN [CUST_NAME] nvarchar(150) NOT NULL;", statement.Sql);
        }

        [Fact]
        public void ChangedDefault_DropsOldConstraintAndAddsNewOne()
        {
            DatabaseSchema source = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CREATED_AT", "datetime", 8, false, 1, 0, 0, "(getdate())")));
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CREATED_AT", "datetime", 8, false, 1, 0, 0, "(sysdatetime())")));

            List<ScriptStatement> statements = Generate(Compare(source, target));

            Assert.Contains(statements, s => s.Sql.Contains("DROP CONSTRAINT [DF_CREATED_AT]"));
            Assert.Contains(statements, s => s.Sql.Contains("DEFAULT (getdate()) FOR [CREATED_AT]"));
            Assert.True(
                statements.FindIndex(s => s.Sql.Contains("DROP CONSTRAINT")) < statements.FindIndex(s => s.Sql.Contains("DEFAULT (getdate())")),
                "the old default has to go before the new one is added");
        }

        [Fact]
        public void DroppedTable_IsMarkedDestructive()
        {
            DatabaseSchema source = Sample.Database();
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST_OLD", Sample.Column("ID", "int")));

            List<ScriptStatement> statements = Generate(Compare(source, target));

            ScriptStatement statement = statements.Find(s => s.Sql.StartsWith("DROP TABLE"));
            Assert.NotNull(statement);
            Assert.True(statement.IsDestructive);
            Assert.Equal(ExecutionPhase.DropTables, statement.Phase);
        }

        [Fact]
        public void DestructiveStatementsDisabled_LeavesAManualNote()
        {
            DatabaseSchema source = Sample.Database();
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST_OLD", Sample.Column("ID", "int")));
            var options = new SyncScriptOptions { AllowDestructiveStatements = false };

            List<ScriptStatement> statements = Generate(Compare(source, target), options);

            Assert.DoesNotContain(statements, s => s.Sql.StartsWith("DROP TABLE"));
            Assert.Contains(statements, s => s.IsManual && s.Sql.Contains("destructive"));
        }

        [Fact]
        public void ForeignKeyDroppedBeforeIndex()
        {
            TableSchema sourceTable = Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int"));
            TableSchema targetTable = Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int"));
            targetTable.ForeignKeys.Add(Sample.ForeignKey("FK_CL_DIST_OLD", "CL_CITY", "CUST_NO", "CITY_NO"));
            targetTable.Indexes.Add(Sample.Index("IX_CL_DIST_OLD", "CUST_NO"));

            List<ScriptStatement> statements = Generate(Compare(Sample.Database(sourceTable), Sample.Database(targetTable)));

            int foreignKeyDrop = statements.FindIndex(s => s.Sql.Contains("DROP CONSTRAINT [FK_CL_DIST_OLD]"));
            int indexDrop = statements.FindIndex(s => s.Sql.Contains("DROP INDEX [IX_CL_DIST_OLD]"));
            Assert.True(foreignKeyDrop >= 0 && indexDrop >= 0);
            Assert.True(foreignKeyDrop < indexDrop, "foreign keys have to be dropped before the objects they block");
        }

        [Fact]
        public void AddedForeignKey_RunsAfterColumnChanges()
        {
            TableSchema sourceTable = Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int"), Sample.Column("PHONE", "varchar", 20, true, 2));
            sourceTable.ForeignKeys.Add(Sample.ForeignKey("FK_CL_DIST_CITY", "CL_CITY", "CUST_NO", "CITY_NO"));
            TableSchema targetTable = Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int"));

            List<ScriptStatement> statements = Generate(Compare(Sample.Database(sourceTable), Sample.Database(targetTable)));

            int addColumn = statements.FindIndex(s => s.Sql.Contains("ADD [PHONE]"));
            int addKey = statements.FindIndex(s => s.Sql.Contains("ADD CONSTRAINT [FK_CL_DIST_CITY]"));
            Assert.True(addKey > addColumn, "foreign keys are added after the columns they depend on");
        }

        [Fact]
        public void CreateTable_IncludesPrimaryKeyAndDefault()
        {
            TableSchema table = Sample.Table(
                "CL_DIST",
                Sample.Column("CUST_NO", "int", 4, false, 1),
                Sample.Column("CREATED_AT", "datetime", 8, false, 2, 0, 0, "(getdate())"));
            table.Indexes.Add(Sample.PrimaryKey("PK_CL_DIST", "CUST_NO"));

            List<ScriptStatement> statements = Generate(Compare(Sample.Database(table), Sample.Database()));

            ScriptStatement statement = statements.Find(s => s.Sql.StartsWith("CREATE TABLE"));
            Assert.NotNull(statement);
            Assert.Contains("CONSTRAINT [PK_CL_DIST] PRIMARY KEY CLUSTERED ([CUST_NO] ASC)", statement.Sql);
            Assert.Contains("CONSTRAINT [DF_CREATED_AT] DEFAULT (getdate())", statement.Sql);
            Assert.Equal(ExecutionPhase.CreateTables, statement.Phase);
        }

        [Fact]
        public void IdentityChange_IsFlaggedAsManual()
        {
            DatabaseSchema source = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int", 4, false, 1, 0, 0, null, true)));
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int", 4, false, 1, 0, 0, null, false)));

            List<ScriptStatement> statements = Generate(Compare(source, target));

            ScriptStatement manual = statements.Find(s => s.IsManual);
            Assert.NotNull(manual);
            Assert.Contains("identity", manual.Sql);
        }

        [Fact]
        public void Selection_LimitsTheScriptToChosenObjects()
        {
            DatabaseSchema source = Sample.Database(
                Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int"), Sample.Column("PHONE", "varchar", 20, true, 2)),
                Sample.Table("CL_ITEM", Sample.Column("ITEM_NO", "int"), Sample.Column("NOTE", "varchar", 50, true, 2)));
            DatabaseSchema target = Sample.Database(
                Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int")),
                Sample.Table("CL_ITEM", Sample.Column("ITEM_NO", "int")));

            SchemaComparisonResult result = Compare(source, target);
            var selection = new List<ObjectKey> { new ObjectKey(ObjectKind.Table, "dbo", "CL_DIST") };

            List<ScriptStatement> statements = new SyncScriptGenerator().Generate(result, selection);

            Assert.Contains(statements, s => s.Sql.Contains("[CL_DIST]"));
            Assert.DoesNotContain(statements, s => s.Sql.Contains("[CL_ITEM]"));
        }

        [Fact]
        public void ProgrammableObjects_AreScriptedInDependencyOrder()
        {
            DatabaseSchema source = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int")));
            source.ProgrammableObjects.Add(Sample.Module(ObjectKind.View, "vw_Balance", "CREATE VIEW dbo.vw_Balance AS SELECT dbo.fn_Tax() AS t", "dbo.fn_Tax"));
            source.ProgrammableObjects.Add(Sample.Module(ObjectKind.ScalarFunction, "fn_Tax", "CREATE FUNCTION dbo.fn_Tax() RETURNS int AS BEGIN RETURN 1 END"));
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int")));

            List<ScriptStatement> statements = Generate(Compare(source, target));

            int functionPosition = statements.FindIndex(s => s.Sql.Contains("fn_Tax"));
            int viewPosition = statements.FindIndex(s => s.Sql.Contains("vw_Balance"));
            Assert.True(functionPosition >= 0 && viewPosition >= 0);
            Assert.True(functionPosition < viewPosition, "a view has to be created after the function it calls");
            Assert.Contains(statements, s => s.Sql.StartsWith("CREATE OR ALTER"));
        }

        [Fact]
        public void DroppedTrigger_UsesDropTriggerStatement()
        {
            DatabaseSchema source = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int")));
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int")));
            ProgrammableObjectSchema trigger = Sample.Module(ObjectKind.Trigger, "TR_CL_DIST_Audit", "CREATE TRIGGER dbo.TR_CL_DIST_Audit ON dbo.CL_DIST AFTER INSERT AS SELECT 1");
            trigger.ParentTable = "dbo.CL_DIST";
            target.ProgrammableObjects.Add(trigger);

            List<ScriptStatement> statements = Generate(Compare(source, target));

            ScriptStatement statement = statements.Find(s => s.Sql.StartsWith("DROP TRIGGER"));
            Assert.NotNull(statement);
            Assert.Equal("DROP TRIGGER [dbo].[TR_CL_DIST_Audit];", statement.Sql);
        }

        [Fact]
        public void Generate_IsDeterministic()
        {
            DatabaseSchema source = Sample.Database(Sample.Table(
                "CL_DIST",
                Sample.Column("CUST_NO", "int", 4, false, 1),
                Sample.Column("PHONE", "varchar", 20, true, 2),
                Sample.Column("NOTE", "nvarchar", 100, true, 3)));
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int", 4, false, 1)));

            SchemaComparisonResult result = Compare(source, target);
            List<ScriptStatement> first = new SyncScriptGenerator().Generate(result);
            List<ScriptStatement> second = new SyncScriptGenerator().Generate(result);

            Assert.Equal(first.Count, second.Count);
            for (int index = 0; index < first.Count; index++)
            {
                Assert.Equal(first[index].Sql, second[index].Sql);
            }
        }

        [Fact]
        public void CreateOrAlter_IsSkippedForOlderServers()
        {
            DatabaseSchema source = Sample.Database();
            source.ProgrammableObjects.Add(Sample.Module(ObjectKind.StoredProcedure, "sp_X", "CREATE PROCEDURE dbo.sp_X AS SELECT 1"));
            DatabaseSchema target = Sample.Database();
            target.ProgrammableObjects.Add(Sample.Module(ObjectKind.StoredProcedure, "sp_X", "CREATE PROCEDURE dbo.sp_X AS SELECT 2"));

            List<ScriptStatement> statements = Generate(Compare(source, target), SyncScriptOptions.ForTargetVersion("11.0.7001.0"));

            Assert.Contains(statements, s => s.Sql.StartsWith("DROP PROCEDURE"));
            Assert.Contains(statements, s => s.Sql.StartsWith("CREATE PROCEDURE"));
            Assert.DoesNotContain(statements, s => s.Sql.StartsWith("CREATE OR ALTER"));
        }
    }
}
