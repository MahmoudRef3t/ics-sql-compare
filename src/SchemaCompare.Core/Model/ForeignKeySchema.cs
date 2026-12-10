using System.Collections.Generic;

namespace SchemaCompare.Core.Model
{
    public sealed class ForeignKeyColumnPair
    {
        public ForeignKeyColumnPair()
        {
        }

        public ForeignKeyColumnPair(string parentColumn, string referencedColumn)
        {
            ParentColumn = parentColumn;
            ReferencedColumn = referencedColumn;
        }

        public string ParentColumn { get; set; }

        public string ReferencedColumn { get; set; }
    }

    public sealed class ForeignKeySchema
    {
        public string Name { get; set; }

        public string ParentSchema { get; set; }

        public string ParentTable { get; set; }

        public string ReferencedSchema { get; set; }

        public string ReferencedTable { get; set; }

        public List<ForeignKeyColumnPair> Columns { get; set; } = new List<ForeignKeyColumnPair>();

        public string DeleteAction { get; set; }

        public string UpdateAction { get; set; }

        public bool IsDisabled { get; set; }

        public bool IsNotTrusted { get; set; }

        /// <summary>Everything that matters when deciding whether the key changed.</summary>
        public string Signature
        {
            get
            {
                var parts = new List<string>();
                parts.Add(ReferencedSchema + "." + ReferencedTable);
                foreach (var pair in Columns)
                {
                    parts.Add(pair.ParentColumn + "->" + pair.ReferencedColumn);
                }

                parts.Add("ON DELETE " + (DeleteAction ?? "NO_ACTION"));
                parts.Add("ON UPDATE " + (UpdateAction ?? "NO_ACTION"));
                return string.Join("; ", parts);
            }
        }
    }
}
