using SchemaCompare.Core.Model;

namespace SchemaCompare.Desktop.Schema
{
    /// <summary>Lets the view models be tested without a SQL Server.</summary>
    public interface ISchemaProvider
    {
        DatabaseSchema Read(string connectionString);
    }
}
