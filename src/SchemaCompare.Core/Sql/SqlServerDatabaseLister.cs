using System;
using System.Collections.Generic;

namespace SchemaCompare.Core.Sql
{
    /// <summary>Lists the databases a login can open on a server, for the database picker.</summary>
    public sealed class SqlServerDatabaseLister
    {
        private readonly ISqlQueryProvider _provider;

        public SqlServerDatabaseLister(ISqlQueryProvider provider)
        {
            if (provider == null)
            {
                throw new ArgumentNullException("provider");
            }

            _provider = provider;
        }

        public List<string> List()
        {
            var names = new List<string>();
            foreach (IDictionary<string, object> row in _provider.Query(SqlServerSchemaQueries.Databases))
            {
                string name = row.GetString("name");
                if (!string.IsNullOrWhiteSpace(name))
                {
                    names.Add(name);
                }
            }

            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names;
        }
    }
}
