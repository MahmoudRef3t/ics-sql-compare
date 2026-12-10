using System.Collections.Generic;
using System.Text;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Script
{
    /// <summary>
    /// Builds the individual T-SQL statements. Kept free of comparison logic so every statement
    /// can be unit tested on its own.
    /// </summary>
    public static class TableScriptBuilder
    {
        public static string CreateTable(TableSchema table)
        {
            var builder = new StringBuilder();
            builder.Append("CREATE TABLE ").Append(SqlIdentifier.Qualify(table.Schema, table.Name)).AppendLine(" (");

            var lines = new List<string>();
            foreach (ColumnSchema column in table.Columns)
            {
                lines.Add("    " + ColumnDefinition(table, column));
            }

            foreach (IndexSchema index in table.Indexes)
            {
                if (index.IsConstraintBacked)
                {
                    lines.Add("    " + ConstraintClause(index));
                }
            }

            foreach (CheckConstraintSchema check in table.CheckConstraints)
            {
                lines.Add("    CONSTRAINT " + SqlIdentifier.Quote(check.Name) + " CHECK " + check.Definition);
            }

            for (int index = 0; index < lines.Count; index++)
            {
                builder.Append(lines[index]);
                if (index < lines.Count - 1)
                {
                    builder.Append(',');
                }

                builder.AppendLine();
            }

            builder.Append(");");
            return builder.ToString();
        }

        public static string ColumnDefinition(TableSchema table, ColumnSchema column)
        {
            if (column.IsComputed)
            {
                return SqlIdentifier.Quote(column.Name) + " AS " + (column.ComputedDefinition ?? "(0)");
            }

            var builder = new StringBuilder();
            builder.Append(SqlIdentifier.Quote(column.Name)).Append(' ').Append(column.TypeDisplay);
            if (column.IsIdentity)
            {
                builder.Append(" IDENTITY(1,1)");
            }

            builder.Append(column.IsNullable ? " NULL" : " NOT NULL");
            if (column.HasDefault)
            {
                builder.Append(" CONSTRAINT ").Append(SqlIdentifier.Quote(DefaultConstraintName(table, column)))
                    .Append(" DEFAULT ").Append(column.DefaultDefinition);
            }

            return builder.ToString();
        }

        public static string AddColumn(TableSchema table, ColumnSchema column)
        {
            return "ALTER TABLE " + SqlIdentifier.Qualify(table.Schema, table.Name)
                + " ADD " + ColumnDefinition(table, column) + ";";
        }

        public static string AlterColumn(TableSchema table, ColumnSchema column)
        {
            var builder = new StringBuilder();
            builder.Append("ALTER TABLE ").Append(SqlIdentifier.Qualify(table.Schema, table.Name))
                .Append(" ALTER COLUMN ").Append(SqlIdentifier.Quote(column.Name)).Append(' ').Append(column.TypeDisplay);
            if (!string.IsNullOrEmpty(column.CollationName))
            {
                builder.Append(" COLLATE ").Append(column.CollationName);
            }

            builder.Append(column.IsNullable ? " NULL" : " NOT NULL").Append(';');
            return builder.ToString();
        }

        public static string DropColumn(TableSchema table, ColumnSchema column)
        {
            return "ALTER TABLE " + SqlIdentifier.Qualify(table.Schema, table.Name)
                + " DROP COLUMN " + SqlIdentifier.Quote(column.Name) + ";";
        }

        public static string AddDefault(TableSchema table, ColumnSchema column)
        {
            return "ALTER TABLE " + SqlIdentifier.Qualify(table.Schema, table.Name)
                + " ADD CONSTRAINT " + SqlIdentifier.Quote(DefaultConstraintName(table, column))
                + " DEFAULT " + column.DefaultDefinition + " FOR " + SqlIdentifier.Quote(column.Name) + ";";
        }

        public static string DropDefault(TableSchema table, ColumnSchema column)
        {
            if (column == null || string.IsNullOrEmpty(column.DefaultConstraintName))
            {
                return null;
            }

            return DropConstraint(table, column.DefaultConstraintName);
        }

        public static string DropConstraint(TableSchema table, string constraintName)
        {
            return "ALTER TABLE " + SqlIdentifier.Qualify(table.Schema, table.Name)
                + " DROP CONSTRAINT " + SqlIdentifier.Quote(constraintName) + ";";
        }

        public static string CreateIndex(TableSchema table, IndexSchema index)
        {
            var builder = new StringBuilder();
            builder.Append("CREATE ").Append(index.IsUnique ? "UNIQUE " : string.Empty);
            builder.Append(ClusteredKeyword(index)).Append(' ');
            builder.Append("INDEX ").Append(SqlIdentifier.Quote(index.Name)).Append(" ON ")
                .Append(SqlIdentifier.Qualify(table.Schema, table.Name)).Append(" (");
            builder.Append(ColumnList(index.KeyColumns));
            builder.Append(')');
            if (index.IncludedColumns != null && index.IncludedColumns.Count > 0)
            {
                builder.Append(" INCLUDE (");
                for (int position = 0; position < index.IncludedColumns.Count; position++)
                {
                    if (position > 0)
                    {
                        builder.Append(", ");
                    }

                    builder.Append(SqlIdentifier.Quote(index.IncludedColumns[position]));
                }

                builder.Append(')');
            }

            if (index.HasFilter && !string.IsNullOrEmpty(index.FilterDefinition))
            {
                builder.Append(" WHERE ").Append(index.FilterDefinition);
            }

            builder.Append(';');
            return builder.ToString();
        }

        public static string DropIndex(TableSchema table, IndexSchema index)
        {
            return "DROP INDEX " + SqlIdentifier.Quote(index.Name) + " ON "
                + SqlIdentifier.Qualify(table.Schema, table.Name) + ";";
        }

        public static string AddConstraint(TableSchema table, IndexSchema index)
        {
            return "ALTER TABLE " + SqlIdentifier.Qualify(table.Schema, table.Name)
                + " ADD " + ConstraintClause(index) + ";";
        }

        public static string AddCheck(TableSchema table, CheckConstraintSchema check)
        {
            return "ALTER TABLE " + SqlIdentifier.Qualify(table.Schema, table.Name)
                + " ADD CONSTRAINT " + SqlIdentifier.Quote(check.Name) + " CHECK " + check.Definition + ";";
        }

        public static string AddForeignKey(TableSchema table, ForeignKeySchema key)
        {
            var builder = new StringBuilder();
            builder.Append("ALTER TABLE ").Append(SqlIdentifier.Qualify(table.Schema, table.Name))
                .Append(" ADD CONSTRAINT ").Append(SqlIdentifier.Quote(key.Name)).Append(" FOREIGN KEY (");
            for (int position = 0; position < key.Columns.Count; position++)
            {
                if (position > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(SqlIdentifier.Quote(key.Columns[position].ParentColumn));
            }

            builder.Append(") REFERENCES ").Append(SqlIdentifier.Qualify(key.ReferencedSchema, key.ReferencedTable)).Append(" (");
            for (int position = 0; position < key.Columns.Count; position++)
            {
                if (position > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(SqlIdentifier.Quote(key.Columns[position].ReferencedColumn));
            }

            builder.Append(')');
            builder.Append(ReferentialAction("ON DELETE ", key.DeleteAction));
            builder.Append(ReferentialAction("ON UPDATE ", key.UpdateAction));
            builder.Append(';');
            return builder.ToString();
        }

        public static string DropForeignKey(TableSchema table, ForeignKeySchema key)
        {
            return DropConstraint(table, key.Name);
        }

        public static string DropTable(TableSchema table)
        {
            return "DROP TABLE " + SqlIdentifier.Qualify(table.Schema, table.Name) + ";";
        }

        public static string CreateSequence(SequenceSchema sequence)
        {
            return "CREATE SEQUENCE " + SqlIdentifier.Qualify(sequence.Schema, sequence.Name)
                + " AS " + (string.IsNullOrEmpty(sequence.DataType) ? "bigint" : sequence.DataType)
                + " START WITH " + sequence.StartValue + " INCREMENT BY " + sequence.Increment + ";";
        }

        public static string AlterSequence(SequenceSchema sequence)
        {
            return "ALTER SEQUENCE " + SqlIdentifier.Qualify(sequence.Schema, sequence.Name)
                + " RESTART WITH " + sequence.StartValue + " INCREMENT BY " + sequence.Increment + ";";
        }

        public static string DropSequence(SequenceSchema sequence)
        {
            return "DROP SEQUENCE " + SqlIdentifier.Qualify(sequence.Schema, sequence.Name) + ";";
        }

        public static string CreateSynonym(SynonymSchema synonym)
        {
            return "CREATE SYNONYM " + SqlIdentifier.Qualify(synonym.Schema, synonym.Name)
                + " FOR " + synonym.BaseObjectName + ";";
        }

        public static string DropSynonym(SynonymSchema synonym)
        {
            return "DROP SYNONYM " + SqlIdentifier.Qualify(synonym.Schema, synonym.Name) + ";";
        }

        public static string DropProgrammableObject(ObjectKind kind, string schema, string name)
        {
            string verb;
            switch (kind)
            {
                case ObjectKind.View:
                    verb = "VIEW";
                    break;
                case ObjectKind.StoredProcedure:
                    verb = "PROCEDURE";
                    break;
                case ObjectKind.Trigger:
                    verb = "TRIGGER";
                    break;
                default:
                    verb = "FUNCTION";
                    break;
            }

            return "DROP " + verb + " " + SqlIdentifier.Qualify(schema, name) + ";";
        }

        private static string ConstraintClause(IndexSchema index)
        {
            var builder = new StringBuilder();
            builder.Append("CONSTRAINT ").Append(SqlIdentifier.Quote(index.Name)).Append(' ');
            builder.Append(index.IsPrimaryKey ? "PRIMARY KEY " : "UNIQUE ");
            builder.Append(ClusteredKeyword(index)).Append(" (");
            builder.Append(ColumnList(index.KeyColumns));
            builder.Append(')');
            return builder.ToString();
        }

        private static string ColumnList(List<IndexColumn> columns)
        {
            var builder = new StringBuilder();
            for (int position = 0; position < columns.Count; position++)
            {
                if (position > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(SqlIdentifier.Quote(columns[position].Name));
                builder.Append(columns[position].Descending ? " DESC" : " ASC");
            }

            return builder.ToString();
        }

        private static string ClusteredKeyword(IndexSchema index)
        {
            return string.Equals(index.TypeDescription, "CLUSTERED", System.StringComparison.OrdinalIgnoreCase)
                ? "CLUSTERED"
                : "NONCLUSTERED";
        }

        private static string ReferentialAction(string prefix, string action)
        {
            if (string.IsNullOrEmpty(action) || string.Equals(action, "NO_ACTION", System.StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            return " " + prefix + action.Replace('_', ' ');
        }

        /// <summary>SQL Server names an inline default DF__table__column__hash; mirror that shape.</summary>
        public static string DefaultConstraintName(TableSchema table, ColumnSchema column)
        {
            if (!string.IsNullOrEmpty(column.DefaultConstraintName))
            {
                return column.DefaultConstraintName;
            }

            return "DF_" + table.Name + "_" + column.Name;
        }
    }
}
