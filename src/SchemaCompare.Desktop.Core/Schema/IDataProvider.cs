using System.Collections.Generic;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Desktop.Schema
{
    /// <summary>
    /// Reads table rows for a data comparison. Narrow on purpose, so the view models can be tested
    /// with fake rows and no SQL Server.
    /// </summary>
    public interface IDataProvider
    {
        IReadOnlyList<IDictionary<string, object>> ReadRows(
            string connectionString,
            TableSchema table,
            IReadOnlyList<string> columns,
            IReadOnlyList<string> orderByColumns,
            int maxRows,
            out bool truncated);
    }
}
