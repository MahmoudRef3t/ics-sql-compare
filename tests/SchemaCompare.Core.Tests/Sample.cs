using System.Collections.Generic;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Tests
{
    /// <summary>Small builders so each test states only what it cares about.</summary>
    internal static class Sample
    {
        public static ColumnSchema Column(
            string name,
            string type,
            int maxLength = 4,
            bool nullable = false,
            int ordinal = 1,
            int precision = 0,
            int scale = 0,
            string defaultValue = null,
            bool identity = false,
            string collation = null)
        {
            return new ColumnSchema
            {
                Name = name,
                TypeName = type,
                MaxLength = maxLength,
                Precision = precision,
                Scale = scale,
                IsNullable = nullable,
                Ordinal = ordinal,
                IsIdentity = identity,
                DefaultDefinition = defaultValue,
                DefaultConstraintName = defaultValue == null ? null : "DF_" + name,
                CollationName = collation
            };
        }

        public static TableSchema Table(string name, params ColumnSchema[] columns)
        {
            return Table("dbo", name, columns);
        }

        public static TableSchema Table(string schema, string name, params ColumnSchema[] columns)
        {
            var table = new TableSchema { Schema = schema, Name = name };
            table.Columns.AddRange(columns);
            return table;
        }

        public static IndexSchema Index(string name, params string[] columns)
        {
            var index = new IndexSchema { Name = name, TypeDescription = "NONCLUSTERED" };
            foreach (string column in columns)
            {
                index.KeyColumns.Add(new IndexColumn(column, false));
            }

            return index;
        }

        public static IndexSchema PrimaryKey(string name, params string[] columns)
        {
            var index = Index(name, columns);
            index.IsPrimaryKey = true;
            index.IsUnique = true;
            index.TypeDescription = "CLUSTERED";
            return index;
        }

        public static ForeignKeySchema ForeignKey(string name, string referencedTable, string parentColumn, string referencedColumn)
        {
            var key = new ForeignKeySchema
            {
                Name = name,
                ParentSchema = "dbo",
                ParentTable = "CL_DIST",
                ReferencedSchema = "dbo",
                ReferencedTable = referencedTable,
                DeleteAction = "NO_ACTION",
                UpdateAction = "NO_ACTION"
            };
            key.Columns.Add(new ForeignKeyColumnPair(parentColumn, referencedColumn));
            return key;
        }

        public static ProgrammableObjectSchema Module(ObjectKind kind, string name, string definition, params string[] dependencies)
        {
            var item = new ProgrammableObjectSchema
            {
                Schema = "dbo",
                Name = name,
                Kind = kind,
                Definition = definition
            };
            item.Dependencies.AddRange(dependencies);
            return item;
        }

        public static DatabaseSchema Database(params TableSchema[] tables)
        {
            var database = new DatabaseSchema { ServerName = "SRV-SQL01", DatabaseName = "Sample", ProductVersion = "15.0.2000.5" };
            database.Tables.AddRange(tables);
            return database;
        }
    }
}
