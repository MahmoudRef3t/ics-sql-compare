using System;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Sql;

namespace SchemaCompare.Data.SqlServer
{
    /// <summary>Convenience entry point: connection string in, full schema out.</summary>
    public static class SqlServerSchemaSource
    {
        public static DatabaseSchema ReadSchema(string connectionString)
        {
            return ReadSchema(connectionString, SchemaScope.All());
        }

        public static DatabaseSchema ReadSchema(string connectionString, SchemaScope scope)
        {
            return ReadSchema(connectionString, scope, null);
        }

        public static DatabaseSchema ReadSchema(string connectionString, SchemaScope scope, Action<string> onPhase)
        {
            using (var provider = new SqlConnectionQueryProvider(connectionString))
            {
                return new SqlServerSchemaReader(provider).Read(scope, onPhase);
            }
        }


        /// <summary>Cheap connectivity check used by the connection dialog's "Test" button.</summary>
        public static bool CanConnect(string connectionString, out string error)
        {
            error = null;
            try
            {
                using (var provider = new SqlConnectionQueryProvider(connectionString, 15))
                {
                    provider.Query("SELECT 1 AS Ok;");
                }

                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }
    }
}
