using System.Collections.Generic;
using SchemaCompare.Core.Data;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Desktop.Schema
{
    /// <summary>Binds one side of a data comparison to a provider and its connection string.</summary>
    public sealed class DataProviderTableReader : ITableDataReader
    {
        private readonly IDataProvider _provider;
        private readonly string _connectionString;

        public DataProviderTableReader(IDataProvider provider, string connectionString)
        {
            _provider = provider;
            _connectionString = connectionString;
        }

        public IReadOnlyList<IDictionary<string, object>> Read(
            TableSchema table,
            IReadOnlyList<string> columns,
            IReadOnlyList<string> orderByColumns,
            int maxRows,
            out bool truncated)
        {
            return _provider.ReadRows(_connectionString, table, columns, orderByColumns, maxRows, out truncated);
        }
    }
}
