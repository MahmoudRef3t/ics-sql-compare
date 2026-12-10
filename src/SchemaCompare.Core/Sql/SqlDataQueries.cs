using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SchemaCompare.Core.Data;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Script;

namespace SchemaCompare.Core.Sql
{
    /// <summary>Builds the SELECT that reads one table's rows in key order.</summary>
    public static class SqlDataQueries
    {
        public static string SelectRows(
            TableSchema table,
            IReadOnlyList<string> columns,
            IReadOnlyList<string> orderByColumns,
            int maxRows)
        {
            var builder = new StringBuilder();
            builder.Append("SELECT TOP (").Append((maxRows + 1).ToString(CultureInfo.InvariantCulture)).Append(") ");
            bool first = true;
            foreach (string column in columns)
            {
                if (!first)
                {
                    builder.Append(", ");
                }

                builder.Append(SqlIdentifier.Quote(column));
                first = false;
            }

            builder.Append(" FROM ").Append(SqlIdentifier.Qualify(table.Schema, table.Name));

            if (orderByColumns != null && orderByColumns.Count > 0)
            {
                builder.Append(" ORDER BY ");
                first = true;
                foreach (string column in orderByColumns)
                {
                    if (!first)
                    {
                        builder.Append(", ");
                    }

                    builder.Append(SqlIdentifier.Quote(column));
                    first = false;
                }
            }

            builder.Append(';');
            return builder.ToString();
        }
    }

    /// <summary>Reads table rows through any query provider, so it can be tested without a server.</summary>
    public sealed class SqlServerDataReader : ITableDataReader
    {
        private readonly ISqlQueryProvider _provider;

        public SqlServerDataReader(ISqlQueryProvider provider)
        {
            _provider = provider;
        }

        public IReadOnlyList<IDictionary<string, object>> Read(
            TableSchema table,
            IReadOnlyList<string> columns,
            IReadOnlyList<string> orderByColumns,
            int maxRows,
            out bool truncated)
        {
            string sql = SqlDataQueries.SelectRows(table, columns, orderByColumns, maxRows);
            IReadOnlyList<IDictionary<string, object>> rows = _provider.Query(sql);
            var list = new List<IDictionary<string, object>>(rows);
            truncated = list.Count > maxRows;
            if (truncated)
            {
                list.RemoveRange(maxRows, list.Count - maxRows);
            }

            return list;
        }
    }
}
