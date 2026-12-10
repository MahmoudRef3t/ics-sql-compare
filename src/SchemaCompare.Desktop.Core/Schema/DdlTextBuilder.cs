using System.Text;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Script;

namespace SchemaCompare.Desktop.Schema
{
    /// <summary>
    /// Produces the text shown in the side-by-side panes: a readable CREATE script for tables and
    /// the stored definition for views, procedures, functions and triggers.
    /// </summary>
    public static class DdlTextBuilder
    {
        public static string ForObject(DatabaseSchema schema, ObjectKey key)
        {
            if (schema == null)
            {
                return string.Empty;
            }

            if (key.Kind == ObjectKind.Table)
            {
                TableSchema table = schema.FindTable(key.Schema, key.Name);
                if (table == null)
                {
                    return string.Empty;
                }

                var builder = new StringBuilder(TableScriptBuilder.CreateTable(table));
                foreach (IndexSchema index in table.Indexes)
                {
                    if (!index.IsConstraintBacked)
                    {
                        builder.AppendLine();
                        builder.Append(TableScriptBuilder.CreateIndex(table, index));
                    }
                }

                foreach (ForeignKeySchema foreignKey in table.ForeignKeys)
                {
                    builder.AppendLine();
                    builder.Append(TableScriptBuilder.AddForeignKey(table, foreignKey));
                }

                return builder.ToString();
            }

            ProgrammableObjectSchema module = schema.FindProgrammable(key.Schema, key.Name);
            return module == null || module.Definition == null ? string.Empty : module.Definition;
        }
    }
}
