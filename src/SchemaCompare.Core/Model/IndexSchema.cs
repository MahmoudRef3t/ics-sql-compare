using System.Collections.Generic;
using System.Linq;

namespace SchemaCompare.Core.Model
{
    public sealed class IndexColumn
    {
        public IndexColumn()
        {
        }

        public IndexColumn(string name, bool descending)
        {
            Name = name;
            Descending = descending;
        }

        public string Name { get; set; }

        public bool Descending { get; set; }
    }

    /// <summary>An index, including the ones that back PRIMARY KEY / UNIQUE constraints.</summary>
    public sealed class IndexSchema
    {
        public string Name { get; set; }

        public bool IsUnique { get; set; }

        public bool IsPrimaryKey { get; set; }

        public bool IsUniqueConstraint { get; set; }

        /// <summary>CLUSTERED or NONCLUSTERED, from sys.indexes.type_desc.</summary>
        public string TypeDescription { get; set; }

        public List<IndexColumn> KeyColumns { get; set; } = new List<IndexColumn>();

        public List<string> IncludedColumns { get; set; } = new List<string>();

        public bool HasFilter { get; set; }

        public string FilterDefinition { get; set; }

        public bool IsDisabled { get; set; }

        /// <summary>Stable text used to compare key column order and direction.</summary>
        public string KeySignature
        {
            get
            {
                return string.Join(", ", KeyColumns.Select(c => c.Name + (c.Descending ? " DESC" : " ASC")));
            }
        }

        public string IncludedSignature
        {
            get { return string.Join(", ", IncludedColumns); }
        }

        public bool IsConstraintBacked
        {
            get { return IsPrimaryKey || IsUniqueConstraint; }
        }
    }
}
