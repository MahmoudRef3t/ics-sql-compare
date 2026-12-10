using System.Collections.Generic;
using SchemaCompare.Core.Data;
using SchemaCompare.Core.Model;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class DataComparisonEngineTests
    {
        private sealed class FakeReader : ITableDataReader
        {
            private readonly Dictionary<string, List<IDictionary<string, object>>> _rows =
                new Dictionary<string, List<IDictionary<string, object>>>();

            public bool Truncate { get; set; }

            public List<string> RequestedColumns { get; } = new List<string>();

            public void Add(string table, params object[] pairs)
            {
                List<IDictionary<string, object>> rows;
                if (!_rows.TryGetValue(table, out rows))
                {
                    rows = new List<IDictionary<string, object>>();
                    _rows[table] = rows;
                }

                var row = new Dictionary<string, object>(System.StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < pairs.Length; i += 2)
                {
                    row[(string)pairs[i]] = pairs[i + 1];
                }

                rows.Add(row);
            }

            public IReadOnlyList<IDictionary<string, object>> Read(
                TableSchema table,
                IReadOnlyList<string> columns,
                IReadOnlyList<string> orderByColumns,
                int maxRows,
                out bool truncated)
            {
                RequestedColumns.Clear();
                RequestedColumns.AddRange(columns);
                truncated = Truncate;

                List<IDictionary<string, object>> rows;
                if (!_rows.TryGetValue(table.FullName, out rows))
                {
                    return new List<IDictionary<string, object>>();
                }

                return rows;
            }
        }

        private static TableSchema CustomerTable()
        {
            TableSchema table = Sample.Table(
                "CL_DIST",
                Sample.Column("CUST_NO", "int"),
                Sample.Column("NAME", "nvarchar", 100, true, 2));
            table.Indexes.Add(Sample.PrimaryKey("PK_CL_DIST", "CUST_NO"));
            return table;
        }

        [Fact]
        public void TableMissingFromTarget_IsSkippedWithAReason()
        {
            TableSchema table = CustomerTable();
            var source = new FakeReader();
            source.Add("dbo.CL_DIST", "CUST_NO", 1, "NAME", "A");

            DataComparisonResult result = new DataComparisonEngine(source, new FakeReader())
                .Compare(Sample.Database(table), Sample.Database());

            TableDataResult skipped = Assert.Single(result.Tables);
            Assert.True(skipped.IsSkipped);
            Assert.Contains("does not exist in the target", skipped.SkipReason);
            Assert.Equal(1, result.SkippedTableCount);
        }

        [Fact]
        public void TableWithoutAnyKey_IsSkippedAndSaysWhy()
        {
            TableSchema table = Sample.Table("CL_LOG", Sample.Column("MESSAGE", "nvarchar", 400, true));
            var source = new FakeReader();

            DataComparisonResult result = new DataComparisonEngine(source, new FakeReader())
                .Compare(Sample.Database(table), Sample.Database(Sample.Table("CL_LOG", Sample.Column("MESSAGE", "nvarchar", 400, true))));

            TableDataResult skipped = Assert.Single(result.Tables);
            Assert.True(skipped.IsSkipped);
            Assert.Contains("no primary key", skipped.SkipReason);
        }

        [Fact]
        public void ComparedTables_ReportInsertsUpdatesAndDeletes()
        {
            TableSchema table = CustomerTable();
            var source = new FakeReader();
            source.Add("dbo.CL_DIST", "CUST_NO", 1, "NAME", "A", "CUST_NO", 2, "NAME", "B");
            var target = new FakeReader();
            target.Add("dbo.CL_DIST", "CUST_NO", 2, "NAME", "B", "CUST_NO", 3, "NAME", "C");

            DataComparisonResult result = new DataComparisonEngine(source, target)
                .Compare(Sample.Database(table), Sample.Database(CustomerTable()));

            TableDataResult compared = Assert.Single(result.Tables);
            Assert.False(compared.IsSkipped);
            Assert.Equal(1, compared.InsertCount);
            Assert.Equal(1, compared.DeleteCount);
            Assert.Equal(2, result.TotalChanges);
            Assert.True(result.HasChanges);
            Assert.Contains("2 rows differ", result.Summary);
        }

        [Fact]
        public void TruncatedReadIsReported()
        {
            TableSchema table = CustomerTable();
            var source = new FakeReader { Truncate = true };
            source.Add("dbo.CL_DIST", "CUST_NO", 1, "NAME", "A");

            DataComparisonResult result = new DataComparisonEngine(source, new FakeReader())
                .Compare(Sample.Database(table), Sample.Database(CustomerTable()));

            TableDataResult compared = Assert.Single(result.Tables);
            Assert.True(compared.IsTruncated);
            Assert.Contains(compared.Notes, note => note.Contains("lower bound"));
        }

        [Fact]
        public void UniqueIndexFallbackIsReportedOnTheResult()
        {
            TableSchema sourceTable = Sample.Table("CL_ITEM", Sample.Column("CODE", "nvarchar", 100), Sample.Column("NAME", "nvarchar", 100, true, 2));
            IndexSchema unique = Sample.Index("IX_CL_ITEM_CODE", "CODE");
            unique.IsUnique = true;
            sourceTable.Indexes.Add(unique);

            TableSchema targetTable = Sample.Table("CL_ITEM", Sample.Column("CODE", "nvarchar", 100), Sample.Column("NAME", "nvarchar", 100, true, 2));
            IndexSchema targetUnique = Sample.Index("IX_CL_ITEM_CODE", "CODE");
            targetUnique.IsUnique = true;
            targetTable.Indexes.Add(targetUnique);

            var source = new FakeReader();
            source.Add("dbo.CL_ITEM", "CODE", "A", "NAME", "one");

            DataComparisonResult result = new DataComparisonEngine(source, new FakeReader())
                .Compare(Sample.Database(sourceTable), Sample.Database(targetTable));

            TableDataResult compared = Assert.Single(result.Tables);
            Assert.True(compared.Keys.IsFallback);
            Assert.Equal("IX_CL_ITEM_CODE", compared.Keys.IndexName);
        }

        [Fact]
        public void ComputedAndIdentityColumnsAreNotRead()
        {
            TableSchema table = Sample.Table(
                "CL_ITEM",
                Sample.Column("ID", "int", 4, false, 1, 0, 0, null, true),
                Sample.Column("NAME", "nvarchar", 100, true, 2),
                Sample.Column("TOTAL", "decimal", 9, true, 3, 18, 2));
            table.Columns[2].IsComputed = true;
            table.Indexes.Add(Sample.PrimaryKey("PK_CL_ITEM", "ID"));

            TableSchema targetTable = Sample.Table(
                "CL_ITEM",
                Sample.Column("ID", "int", 4, false, 1, 0, 0, null, true),
                Sample.Column("NAME", "nvarchar", 100, true, 2),
                Sample.Column("TOTAL", "decimal", 9, true, 3, 18, 2));
            targetTable.Columns[2].IsComputed = true;
            targetTable.Indexes.Add(Sample.PrimaryKey("PK_CL_ITEM", "ID"));

            var source = new FakeReader();
            new DataComparisonEngine(source, new FakeReader())
                .Compare(Sample.Database(table), Sample.Database(targetTable));

            Assert.Equal(new[] { "NAME" }, source.RequestedColumns.ToArray());
        }
    }
}
