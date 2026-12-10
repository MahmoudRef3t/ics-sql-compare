using System;
using System.Collections.Generic;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Data
{
    public enum DataKeySource
    {
        /// <summary>The table has a primary key.</summary>
        PrimaryKey = 0,

        /// <summary>No primary key, so a unique index was picked automatically.</summary>
        UniqueIndex = 1,

        /// <summary>The caller supplied the key columns.</summary>
        UserSelected = 2,

        /// <summary>Nothing identifies a row; the table cannot be compared.</summary>
        None = 3
    }

    /// <summary>
    /// Which columns identify a row in a data comparison. A primary key is the natural answer; when
    /// a table has none, a unique index is used instead and the choice is reported so the UI can say
    /// so rather than silently comparing the wrong way.
    /// </summary>
    public sealed class DataKeyChoice
    {
        public DataKeyChoice(DataKeySource source, string indexName, IReadOnlyList<string> columns, string reason)
        {
            Source = source;
            IndexName = indexName;
            Columns = columns ?? new List<string>();
            Reason = reason;
        }

        public DataKeySource Source { get; }

        /// <summary>Name of the index that backs the key, when there is one.</summary>
        public string IndexName { get; }

        public IReadOnlyList<string> Columns { get; }

        /// <summary>Why this key was chosen, in words a developer can read in the UI.</summary>
        public string Reason { get; }

        public bool IsUsable
        {
            get { return Source != DataKeySource.None && Columns.Count > 0; }
        }

        /// <summary>True when the key is not a real primary key, so the UI must label it.</summary>
        public bool IsFallback
        {
            get { return Source == DataKeySource.UniqueIndex; }
        }

        public string KeyText
        {
            get { return string.Join(", ", Columns); }
        }

        public static DataKeyChoice None(string reason)
        {
            return new DataKeyChoice(DataKeySource.None, null, new List<string>(), reason);
        }
    }

    /// <summary>Works out how to identify a row: primary key first, then the closest unique index.</summary>
    public static class DataKeyResolver
    {
        public static DataKeyChoice Resolve(TableSchema table)
        {
            if (table == null)
            {
                return DataKeyChoice.None("no table");
            }

            IndexSchema primaryKey = null;
            var uniqueCandidates = new List<IndexSchema>();

            foreach (IndexSchema index in table.Indexes)
            {
                if (index.IsPrimaryKey)
                {
                    if (primaryKey == null)
                    {
                        primaryKey = index;
                    }

                    continue;
                }

                if (!index.IsUnique || index.IsDisabled || index.HasFilter)
                {
                    continue;
                }

                if (index.KeyColumns.Count == 0)
                {
                    continue;
                }

                if (!AllColumnsExist(table, index) || !AllColumnsNotNull(table, index))
                {
                    continue;
                }

                uniqueCandidates.Add(index);
            }

            if (primaryKey != null && AllColumnsExist(table, primaryKey))
            {
                return new DataKeyChoice(
                    DataKeySource.PrimaryKey,
                    primaryKey.Name,
                    ColumnNames(primaryKey),
                    "primary key " + primaryKey.Name + " (" + JoinNames(primaryKey) + ")");
            }

            // Narrowest unique index first, then alphabetical so the same schema always resolves
            // to the same key.
            uniqueCandidates.Sort(delegate (IndexSchema left, IndexSchema right)
            {
                int byColumns = left.KeyColumns.Count.CompareTo(right.KeyColumns.Count);
                if (byColumns != 0)
                {
                    return byColumns;
                }

                return string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);
            });

            if (uniqueCandidates.Count > 0)
            {
                IndexSchema chosen = uniqueCandidates[0];
                return new DataKeyChoice(
                    DataKeySource.UniqueIndex,
                    chosen.Name,
                    ColumnNames(chosen),
                    "no primary key, so the unique index " + chosen.Name + " (" + JoinNames(chosen) + ") was used instead");
            }

            return DataKeyChoice.None("no primary key and no unique index with non-nullable columns, so rows cannot be matched");
        }

        private static bool AllColumnsExist(TableSchema table, IndexSchema index)
        {
            foreach (IndexColumn column in index.KeyColumns)
            {
                if (table.FindColumn(column.Name) == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool AllColumnsNotNull(TableSchema table, IndexSchema index)
        {
            foreach (IndexColumn column in index.KeyColumns)
            {
                ColumnSchema schema = table.FindColumn(column.Name);
                if (schema == null || schema.IsNullable)
                {
                    return false;
                }
            }

            return true;
        }

        private static List<string> ColumnNames(IndexSchema index)
        {
            var names = new List<string>();
            foreach (IndexColumn column in index.KeyColumns)
            {
                names.Add(column.Name);
            }

            return names;
        }

        private static string JoinNames(IndexSchema index)
        {
            return string.Join(", ", ColumnNames(index).ToArray());
        }
    }
}
