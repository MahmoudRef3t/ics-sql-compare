using SchemaCompare.Core.Model;
using SchemaCompare.Data.SqlServer;

namespace SchemaCompare.Desktop.Schema
{
    public sealed class SqlSchemaProvider : ISchemaProvider
    {
        public DatabaseSchema Read(string connectionString, SchemaScope scope)
        {
            return SqlServerSchemaSource.ReadSchema(connectionString, scope);
        }

        public DatabaseSchema Read(string connectionString, SchemaScope scope, System.Action<string> onPhase)
        {
            return SqlServerSchemaSource.ReadSchema(connectionString, scope, onPhase);
        }
    }
}
