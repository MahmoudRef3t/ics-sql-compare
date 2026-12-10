using SchemaCompare.Core.Model;

namespace SchemaCompare.Desktop.Schema
{
    /// <summary>Lets the view models be tested without a SQL Server.</summary>
    public interface ISchemaProvider
    {
        /// <summary>Reads the database, limited to the object types in <paramref name="scope"/>.</summary>
        DatabaseSchema Read(string connectionString, SchemaScope scope);

        /// <summary>
        /// The same read, reporting each phase as it starts ("tables", "indexes", "keys",
        /// "programmable", "sequences", "synonyms"). The caller counts the steps.
        /// </summary>
        DatabaseSchema Read(string connectionString, SchemaScope scope, System.Action<string> onPhase);
    }
}
