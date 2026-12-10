using System;
using System.Collections.Generic;

namespace SchemaCompare.Core.Model
{
    /// <summary>
    /// Everything the comparer needs about one database. Built either from a live SQL Server
    /// connection or from a saved snapshot file, which is why it carries no connection details.
    /// </summary>
    public sealed class DatabaseSchema
    {
        public string ServerName { get; set; }

        public string DatabaseName { get; set; }

        public string ProductVersion { get; set; }

        public DateTime CapturedAtUtc { get; set; }

        public List<TableSchema> Tables { get; set; } = new List<TableSchema>();

        public List<ProgrammableObjectSchema> ProgrammableObjects { get; set; } = new List<ProgrammableObjectSchema>();

        public List<SequenceSchema> Sequences { get; set; } = new List<SequenceSchema>();

        public List<SynonymSchema> Synonyms { get; set; } = new List<SynonymSchema>();

        /// <summary>
        /// Catalog parts the server refused to answer for (an old server without sys.sequences, a
        /// login that cannot see a view). A comparison carries on without them and says so.
        /// </summary>
        public List<SkippedObjectType> SkippedTypes { get; set; } = new List<SkippedObjectType>();

        public string DisplayName
        {
            get
            {
                if (string.IsNullOrEmpty(ServerName))
                {
                    return DatabaseName ?? string.Empty;
                }

                return ServerName + " / " + DatabaseName;
            }
        }

        public TableSchema FindTable(string schema, string name)
        {
            foreach (var table in Tables)
            {
                if (string.Equals(table.Schema, schema, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(table.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return table;
                }
            }

            return null;
        }

        public ProgrammableObjectSchema FindProgrammable(string schema, string name)
        {
            foreach (var item in ProgrammableObjects)
            {
                if (string.Equals(item.Schema, schema, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }

            return null;
        }
    }
}
