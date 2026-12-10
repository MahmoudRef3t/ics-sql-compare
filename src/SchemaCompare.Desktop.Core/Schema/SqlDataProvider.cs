using System.Collections.Generic;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Sql;
using SchemaCompare.Data.SqlServer;

namespace SchemaCompare.Desktop.Schema
{
    /// <summary>Reads rows from a real SQL Server. One short connection per table read.</summary>
    public sealed class SqlDataProvider : IDataProvider
    {
        public IReadOnlyList<IDictionary<string, object>> ReadRows(
            string connectionString,
            TableSchema table,
            IReadOnlyList<string> columns,
            IReadOnlyList<string> orderByColumns,
            int maxRows,
            out bool truncated)
        {
            using (var provider = new SqlConnectionQueryProvider(connectionString))
            {
                var reader = new SqlServerDataReader(provider);
                return reader.Read(table, columns, orderByColumns, maxRows, out truncated);
            }
        }
    }
}
