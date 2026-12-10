using System.Collections.Generic;
using SchemaCompare.Core.Data;
using SchemaCompare.Core.Model;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class DataComparerTests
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

        private static Dictionary<string, object> Row(params object[] pairs)
        {
            var row = new Dictionary<string, object>(System.StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < pairs.Length; i += 2)
            {
                row[(string)pairs[i]] = pairs[i + 1];
            }

            return row;
        }

        [Fact]
        public void IdenticalRows_ProduceNoChanges()
        {
            TableSchema table = CustomerTable();
            DataKeyChoice keys = DataKeyResolver.Resolve(table);

            var source = new List<IDictionary<string, object>>
            {
                Row("CUST_NO", 1, "NAME", "Ahmed", "BALANCE", 10.5m)
            };
            var target = new List<IDictionary<string, object>>
            {
                Row("CUST_NO", 1, "NAME", "Ahmed", "BALANCE", 10.5m)
            };

            TableDataResult result = new DataComparer().CompareTable(table, keys, source, target);

            Assert.Equal(0, result.ChangeCount);
            Assert.False(result.IsSkipped);
        }

        [Fact]
        public void RowMissingFromTarget_IsInsertedWithEveryColumn()
        {
            TableSchema table = CustomerTable();
            DataKeyChoice keys = DataKeyResolver.Resolve(table);

            var source = new List<IDictionary<string, object>>
            {
                Row("CUST_NO", 7, "NAME", "Mona", "BALANCE", 12.25m)
            };

            TableDataResult result = new DataComparer().CompareTable(table, keys, source, new List<IDictionary<string, object>>());

            Assert.Equal(1, result.InsertCount);
            RowChange change = Assert.Single(result.Changes);
            Assert.Equal(RowChangeKind.Insert, change.Kind);
            Assert.Equal(3, change.Values.Count);
            Assert.Equal("CUST_NO=7", change.KeyText);
        }

        [Fact]
        public void RowOnlyInTarget_IsDeleted()
        {
            TableSchema table = CustomerTable();
            DataKeyChoice keys = DataKeyResolver.Resolve(table);

            var target = new List<IDictionary<string, object>>
            {
                Row("CUST_NO", 9, "NAME", "Old", "BALANCE", 1m)
            };

            TableDataResult result = new DataComparer().CompareTable(table, keys, new List<IDictionary<string, object>>(), target);

            Assert.Equal(1, result.DeleteCount);
            RowChange change = Assert.Single(result.Changes);
            Assert.Equal(RowChangeKind.Delete, change.Kind);
            Assert.Empty(change.Values);
        }

        [Fact]
        public void ChangedValue_IsUpdatedAndOnlyChangedColumnsAreListed()
        {
            TableSchema table = CustomerTable();
            DataKeyChoice keys = DataKeyResolver.Resolve(table);

            var source = new List<IDictionary<string, object>>
            {
                Row("CUST_NO", 3, "NAME", "New name", "BALANCE", 5m)
            };
            var target = new List<IDictionary<string, object>>
            {
                Row("CUST_NO", 3, "NAME", "Old name", "BALANCE", 5m)
            };

            TableDataResult result = new DataComparer().CompareTable(table, keys, source, target);

            Assert.Equal(1, result.UpdateCount);
            RowChange change = Assert.Single(result.Changes);
            Assert.Equal(RowChangeKind.Update, change.Kind);
            ColumnValue value = Assert.Single(change.Values);
            Assert.Equal("NAME", value.Column);
            Assert.Equal("New name", value.Value);
        }

        [Fact]
        public void UnsortedRows_AreMatchedByKey()
        {
            TableSchema table = CustomerTable();
            DataKeyChoice keys = DataKeyResolver.Resolve(table);

            var source = new List<IDictionary<string, object>>
            {
                Row("CUST_NO", 30, "NAME", "C", "BALANCE", 0m),
                Row("CUST_NO", 10, "NAME", "A", "BALANCE", 0m),
                Row("CUST_NO", 20, "NAME", "B", "BALANCE", 0m)
            };
            var target = new List<IDictionary<string, object>>
            {
                Row("CUST_NO", 20, "NAME", "B", "BALANCE", 0m),
                Row("CUST_NO", 10, "NAME", "A", "BALANCE", 0m)
            };

            TableDataResult result = new DataComparer().CompareTable(table, keys, source, target);

            Assert.Equal(1, result.InsertCount);
            Assert.Equal(0, result.UpdateCount);
            Assert.Equal(0, result.DeleteCount);
            Assert.Equal("CUST_NO=30", result.Changes[0].KeyText);
        }

        [Fact]
        public void SameNumberInDifferentDotNetTypes_IsNotAChange()
        {
            TableSchema table = CustomerTable();
            DataKeyChoice keys = DataKeyResolver.Resolve(table);

            var source = new List<IDictionary<string, object>>
            {
                Row("CUST_NO", 1, "NAME", "Ahmed", "BALANCE", 10)
            };
            var target = new List<IDictionary<string, object>>
            {
                Row("CUST_NO", 1, "NAME", "Ahmed", "BALANCE", 10.00m)
            };

            TableDataResult result = new DataComparer().CompareTable(table, keys, source, target);

            Assert.Equal(0, result.ChangeCount);
        }

        [Fact]
        public void IdentityAndComputedColumns_AreNotScripted()
        {
            TableSchema table = Sample.Table(
                "CL_ITEM",
                Sample.Column("ID", "int", 4, false, 1, 0, 0, null, true),
                Sample.Column("NAME", "nvarchar", 100, true, 2),
                Sample.Column("TOTAL", "decimal", 9, true, 3, 18, 2));
            table.Columns[2].IsComputed = true;
            table.Columns[2].ComputedDefinition = "[QTY] * [PRICE]";
            table.Indexes.Add(Sample.PrimaryKey("PK_CL_ITEM", "ID"));

            DataKeyChoice keys = DataKeyResolver.Resolve(table);
            var source = new List<IDictionary<string, object>>
            {
                Row("ID", 5, "NAME", "Widget", "TOTAL", 12m)
            };

            TableDataResult result = new DataComparer().CompareTable(table, keys, source, new List<IDictionary<string, object>>());

            RowChange change = Assert.Single(result.Changes);
            ColumnValue value = Assert.Single(change.Values);
            Assert.Equal("NAME", value.Column);
            Assert.Contains(result.Notes, note => note.Contains("identity"));
            Assert.Contains(result.Notes, note => note.Contains("computed"));
        }

        [Fact]
        public void StatementCap_TrimsChangesAndSaysSo()
        {
            TableSchema table = CustomerTable();
            DataKeyChoice keys = DataKeyResolver.Resolve(table);
            var options = new DataCompareOptions { MaxStatementsPerTable = 2 };
            var source = new List<IDictionary<string, object>>();
            for (int i = 1; i <= 5; i++)
            {
                source.Add(Row("CUST_NO", i, "NAME", "N" + i, "BALANCE", 0m));
            }

            TableDataResult result = new DataComparer(options).CompareTable(table, keys, source, new List<IDictionary<string, object>>());

            Assert.Equal(2, result.InsertCount);
            Assert.Contains(result.Notes, note => note.Contains("first 2"));
        }
    }
}
