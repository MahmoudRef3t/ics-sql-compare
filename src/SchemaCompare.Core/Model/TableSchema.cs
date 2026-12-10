using System.Collections.Generic;

namespace SchemaCompare.Core.Model
{
    /// <summary>A user table with its columns, indexes, foreign keys and check constraints.</summary>
    public sealed class TableSchema
    {
        public string Schema { get; set; }

        public string Name { get; set; }

        public List<ColumnSchema> Columns { get; set; } = new List<ColumnSchema>();

        public List<IndexSchema> Indexes { get; set; } = new List<IndexSchema>();

        public List<ForeignKeySchema> ForeignKeys { get; set; } = new List<ForeignKeySchema>();

        public List<CheckConstraintSchema> CheckConstraints { get; set; } = new List<CheckConstraintSchema>();

        public ObjectKey Key
        {
            get { return new ObjectKey(ObjectKind.Table, Schema, Name); }
        }

        public string FullName
        {
            get { return string.IsNullOrEmpty(Schema) ? Name : Schema + "." + Name; }
        }

        public ColumnSchema FindColumn(string name)
        {
            foreach (var column in Columns)
            {
                if (string.Equals(column.Name, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }
            }

            return null;
        }

        public IndexSchema FindIndex(string name)
        {
            foreach (var index in Indexes)
            {
                if (string.Equals(index.Name, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            return null;
        }

        public ForeignKeySchema FindForeignKey(string name)
        {
            foreach (var fk in ForeignKeys)
            {
                if (string.Equals(fk.Name, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return fk;
                }
            }

            return null;
        }

        public CheckConstraintSchema FindCheck(string name)
        {
            foreach (var check in CheckConstraints)
            {
                if (string.Equals(check.Name, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return check;
                }
            }

            return null;
        }
    }
}
