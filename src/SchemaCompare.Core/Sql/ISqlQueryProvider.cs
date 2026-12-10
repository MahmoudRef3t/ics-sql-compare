using System.Collections.Generic;

namespace SchemaCompare.Core.Sql
{
    /// <summary>
    /// The only thing the reader needs from a connection. Keeping it this narrow is what lets the
    /// schema reader be unit tested against fake rows instead of a live SQL Server.
    /// </summary>
    public interface ISqlQueryProvider
    {
        IReadOnlyList<IDictionary<string, object>> Query(string sql);
    }
}
