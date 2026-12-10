using System.Collections.Generic;
using SchemaCompare.Core.Data;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Script;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class DataScriptBuilderTests
    {
        private static TableSchema CustomerTable()
        {
            TableSchema table = Sample.Table(
                "CL_DIST",
                Sample.Column("CUST_NO", "int"),
                Sample.Column("NAME", "nvarchar", 100, true, 2),
                Sample.Column("BALANCE", "decimal", 9, false, 3, 18, 2));
            table.Indexes.Add(Sample.PrimaryKey("PK_CL_DIST", "CUST_NO"));
            return table;
        }

        private static RowChange Change(TableSchema table, RowChangeKind kind, int key, params object[] values)
        {
            var keyValues = new List<ColumnValue>
            {
                new ColumnValue("CUST_NO", key, "int")
            };
            var change = new RowChange(kind, table.Key, keyValues);
            if (kind == RowChangeKind.Insert)
            {
                // The comparer lists the key column among the inserted values, so the helper does too.
                change.Values.Add(new ColumnValue("CUST_NO", key, "int"));
            }

            for (int i = 0; i < values.Length; i += 2)
            {
                change.Values.Add(new ColumnValue((string)values[i], values[i + 1], "nvarchar"));
            }

            return change;
        }

        private static DataComparisonResult Result(params TableDataResult[] tables)
        {
            var result = new DataComparisonResult();
            result.Tables.AddRange(tables);
            return result;
        }

        private static TableDataResult WithChanges(TableSchema table, params RowChange[] changes)
        {
            var result = new TableDataResult(table, DataKeyResolver.Resolve(table));
            result.Changes.AddRange(changes);
            foreach (RowChange change in changes)
            {
                if (change.Kind == RowChangeKind.Insert)
                {
                    result.InsertCount++;
                }
                else if (change.Kind == RowChangeKind.Update)
                {
                    result.UpdateCount++;
                }
                else
                {
                    result.DeleteCount++;
                }
            }

            return result;
        }

        [Fact]
        public void InsertBecomesOneStatement()
        {
            TableSchema table = CustomerTable();
            List<ScriptStatement> statements = DataScriptBuilder.Build(
                Result(WithChanges(table, Change(table, RowChangeKind.Insert, 7, "NAME", "Mona"))));

            ScriptStatement statement = Assert.Single(statements);
            Assert.Equal("INSERT INTO [dbo].[CL_DIST] ([CUST_NO], [NAME]) VALUES (7, N'Mona');", statement.Sql);
            Assert.Equal(ExecutionPhase.DataInsert, statement.Phase);
            Assert.False(statement.IsDestructive);
            Assert.Contains("insert row", statement.Description);
            Assert.Contains("CUST_NO=7", statement.Description);
        }

        [Fact]
        public void UpdateCarriesKeyInWhereClause()
        {
            TableSchema table = CustomerTable();
            List<ScriptStatement> statements = DataScriptBuilder.Build(
                Result(WithChanges(table, Change(table, RowChangeKind.Update, 12, "NAME", "New"))));

            ScriptStatement statement = Assert.Single(statements);
            Assert.Equal("UPDATE [dbo].[CL_DIST] SET [NAME] = N'New' WHERE [CUST_NO] = 12;", statement.Sql);
            Assert.Equal(ExecutionPhase.DataUpdate, statement.Phase);
            Assert.False(statement.IsDestructive);
        }

        [Fact]
        public void DeleteIsDestructiveAndUsesTheKey()
        {
            TableSchema table = CustomerTable();
            List<ScriptStatement> statements = DataScriptBuilder.Build(
                Result(WithChanges(table, Change(table, RowChangeKind.Delete, 4))));

            ScriptStatement statement = Assert.Single(statements);
            Assert.Equal("DELETE FROM [dbo].[CL_DIST] WHERE [CUST_NO] = 4;", statement.Sql);
            Assert.True(statement.IsDestructive);
            Assert.Equal(ExecutionPhase.DataDelete, statement.Phase);
        }

        [Fact]
        public void DeletesRunBeforeInsertsAndChildrenGoFirst()
        {
            TableSchema parent = Sample.Table("CL_PARENT", Sample.Column("ID", "int"));
            parent.Indexes.Add(Sample.PrimaryKey("PK_CL_PARENT", "ID"));
            TableSchema child = Sample.Table("CL_CHILD", Sample.Column("ID", "int"), Sample.Column("PARENT_ID", "int", 4, false, 2));
            child.Indexes.Add(Sample.PrimaryKey("PK_CL_CHILD", "ID"));
            child.ForeignKeys.Add(Sample.ForeignKey("FK_CL_CHILD_PARENT", "CL_PARENT", "PARENT_ID", "ID"));

            var parentChange = new RowChange(RowChangeKind.Delete, parent.Key, new List<ColumnValue> { new ColumnValue("ID", 1, "int") });
            var childChange = new RowChange(RowChangeKind.Delete, child.Key, new List<ColumnValue> { new ColumnValue("ID", 10, "int") });
            var insert = new RowChange(RowChangeKind.Insert, parent.Key, new List<ColumnValue> { new ColumnValue("ID", 2, "int") });

            List<ScriptStatement> statements = DataScriptBuilder.Build(
                Result(WithChanges(parent, parentChange, insert), WithChanges(child, childChange)));

            Assert.Equal(3, statements.Count);
            Assert.Equal(ExecutionPhase.DataDelete, statements[0].Phase);
            Assert.Contains("CL_CHILD", statements[0].Sql);
            Assert.Contains("CL_PARENT", statements[1].Sql);
            Assert.Equal(ExecutionPhase.DataInsert, statements[2].Phase);
        }

        [Fact]
        public void UnscriptableValueBecomesAManualRow()
        {
            TableSchema table = Sample.Table(
                "CL_WEIRD",
                Sample.Column("ID", "int"),
                Sample.Column("BLOB", "sql_variant", 4, true, 2));
            table.Indexes.Add(Sample.PrimaryKey("PK_CL_WEIRD", "ID"));

            var change = new RowChange(RowChangeKind.Insert, table.Key, new List<ColumnValue> { new ColumnValue("ID", 1, "int") });
            change.Values.Add(new ColumnValue("ID", 1, "int"));
            change.Values.Add(new ColumnValue("BLOB", System.TimeSpan.FromSeconds(2), "sql_variant"));

            List<ScriptStatement> statements = DataScriptBuilder.Build(Result(WithChanges(table, change)));

            ScriptStatement statement = Assert.Single(statements);
            Assert.True(statement.IsManual);
            Assert.False(statement.IsSelected);
            Assert.StartsWith("-- cannot script", statement.Sql);
            Assert.Contains("BLOB", statement.Sql);
        }

        [Fact]
        public void OnlyTableOptionFiltersTheScript()
        {
            TableSchema first = CustomerTable();
            TableSchema second = Sample.Table("CL_OTHER", Sample.Column("CUST_NO", "int"));
            second.Indexes.Add(Sample.PrimaryKey("PK_CL_OTHER", "CUST_NO"));

            DataComparisonResult result = Result(
                WithChanges(first, Change(first, RowChangeKind.Insert, 1, "NAME", "A")),
                WithChanges(second, Change(second, RowChangeKind.Insert, 2, "NAME", "B")));

            List<ScriptStatement> statements = DataScriptBuilder.Build(result, new DataScriptOptions { OnlyTable = second.Key });

            ScriptStatement statement = Assert.Single(statements);
            Assert.Contains("CL_OTHER", statement.Sql);
        }
    }
}
