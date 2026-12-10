using System.Collections.Generic;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Sql;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class SqlDataQueriesTests
    {
        private sealed class FakeProvider : ISqlQueryProvider
        {
            private readonly List<IDictionary<string, object>> _rows;

            public FakeProvider(List<IDictionary<string, object>> rows)
            {
                _rows = rows;
            }

            public string LastSql { get; private set; }

            public IReadOnlyList<IDictionary<string, object>> Query(string sql)
            {
                LastSql = sql;
                return _rows;
            }
        }

        [Fact]
        public void SelectReadsOneRowMoreThanTheCap()
        {
            TableSchema table = Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int"), Sample.Column("NAME", "nvarchar", 100, true, 2));

            string sql = SqlDataQueries.SelectRows(table, new[] { "CUST_NO", "NAME" }, new[] { "CUST_NO" }, 100);

            Assert.Equal("SELECT TOP (101) [CUST_NO], [NAME] FROM [dbo].[CL_DIST] ORDER BY [CUST_NO];", sql);
        }

        [Fact]
        public void ReaderDropsTheExtraRowAndReportsTruncation()
        {
            TableSchema table = Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int"));
            var rows = new List<IDictionary<string, object>>
            {
                new Dictionary<string, object> { { "CUST_NO", 1 } },
                new Dictionary<string, object> { { "CUST_NO", 2 } },
                new Dictionary<string, object> { { "CUST_NO", 3 } }
            };
            var provider = new FakeProvider(rows);
            var reader = new SqlServerDataReader(provider);

            bool truncated;
            IReadOnlyList<IDictionary<string, object>> read = reader.Read(table, new[] { "CUST_NO" }, new[] { "CUST_NO" }, 2, out truncated);

            Assert.True(truncated);
            Assert.Equal(2, read.Count);
            Assert.Contains("TOP (3)", provider.LastSql);
        }
    }
}
