using System;
using System.Collections.Generic;
using System.Diagnostics;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Data
{
    /// <summary>Reads the rows of one table from one side. Kept narrow so tests can fake it.</summary>
    public interface ITableDataReader
    {
        IReadOnlyList<IDictionary<string, object>> Read(
            TableSchema table,
            IReadOnlyList<string> columns,
            IReadOnlyList<string> orderByColumns,
            int maxRows,
            out bool truncated);
    }

    /// <summary>
    /// Plans and runs a whole data comparison: which tables, which key, which columns, then the
    /// per-table comparison. Tables that cannot be compared come back as skipped with a reason
    /// instead of silently disappearing.
    /// </summary>
    public sealed class DataComparisonEngine
    {
        private readonly ITableDataReader _source;
        private readonly ITableDataReader _target;
        private readonly DataCompareOptions _options;
        private readonly DataComparer _comparer;

        public DataComparisonEngine(ITableDataReader source, ITableDataReader target, DataCompareOptions options = null)
        {
            if (source == null)
            {
                throw new ArgumentNullException("source");
            }

            if (target == null)
            {
                throw new ArgumentNullException("target");
            }

            _source = source;
            _target = target;
            _options = options ?? new DataCompareOptions();
            _comparer = new DataComparer(_options);
        }

        public DataComparisonResult Compare(DatabaseSchema sourceSchema, DatabaseSchema targetSchema)
        {
            if (sourceSchema == null)
            {
                throw new ArgumentNullException("sourceSchema");
            }

            if (targetSchema == null)
            {
                throw new ArgumentNullException("targetSchema");
            }

            var watch = Stopwatch.StartNew();
            var result = new DataComparisonResult();

            var tables = new List<TableSchema>(sourceSchema.Tables);
            tables.Sort(delegate (TableSchema left, TableSchema right)
            {
                return string.Compare(left.FullName, right.FullName, StringComparison.OrdinalIgnoreCase);
            });

            foreach (TableSchema table in tables)
            {
                TableSchema counterpart = targetSchema.FindTable(table.Schema, table.Name);
                if (counterpart == null)
                {
                    result.Tables.Add(TableDataResult.Skipped(
                        table,
                        DataKeyChoice.None("the table does not exist in the target"),
                        "the table does not exist in the target yet; sync the schema first"));
                    continue;
                }

                DataKeyChoice keys = DataKeyResolver.Resolve(table);
                if (!keys.IsUsable)
                {
                    TableDataResult skipped = TableDataResult.Skipped(table, keys, keys.Reason);
                    DataKeyChoice targetKeys = DataKeyResolver.Resolve(counterpart);
                    if (targetKeys.IsUsable && targetKeys.Source != keys.Source)
                    {
                        skipped.Notes.Add("the target side would resolve to: " + targetKeys.Reason);
                    }

                    result.Tables.Add(skipped);
                    continue;
                }

                DataKeyChoice targetKeyChoice = DataKeyResolver.Resolve(counterpart);
                if (targetKeyChoice.IsUsable && !SameColumns(keys.Columns, targetKeyChoice.Columns))
                {
                    TableDataResult skipped = TableDataResult.Skipped(
                        table,
                        keys,
                        "the two databases identify rows differently (" + keys.Reason + " vs " + targetKeyChoice.Reason + ")");
                    result.Tables.Add(skipped);
                    continue;
                }

                List<string> columns = ReadableColumns(table);
                if (columns.Count == 0)
                {
                    result.Tables.Add(TableDataResult.Skipped(table, keys, "the table has no columns that can be compared"));
                    continue;
                }

                bool sourceTruncated;
                bool targetTruncated;
                IReadOnlyList<IDictionary<string, object>> sourceRows =
                    _source.Read(table, columns, keys.Columns, _options.MaxRowsPerTable, out sourceTruncated);
                IReadOnlyList<IDictionary<string, object>> targetRows =
                    _target.Read(counterpart, columns, keys.Columns, _options.MaxRowsPerTable, out targetTruncated);

                TableDataResult tableResult = _comparer.CompareTable(table, keys, sourceRows, targetRows);
                tableResult.IsTruncated = sourceTruncated || targetTruncated;
                if (tableResult.IsTruncated)
                {
                    tableResult.Notes.Add("only the first " + _options.MaxRowsPerTable
                        + " rows of each side were read, so the counts are a lower bound");
                }

                result.Tables.Add(tableResult);
            }

            watch.Stop();
            result.Elapsed = watch.Elapsed;
            return result;
        }

        /// <summary>The columns worth reading: no computed, rowversion or identity columns.</summary>
        public List<string> ReadableColumns(TableSchema table)
        {
            var columns = new List<string>();
            foreach (ColumnSchema column in table.Columns)
            {
                if (_options.SkipComputedAndRowVersion && column.IsComputed)
                {
                    continue;
                }

                string type = (column.TypeName ?? string.Empty).ToLowerInvariant();
                if (type == "timestamp" || type == "rowversion")
                {
                    continue;
                }

                if (column.IsIdentity)
                {
                    continue;
                }

                columns.Add(column.Name);
            }

            return columns;
        }

        private static bool SameColumns(IReadOnlyList<string> left, IReadOnlyList<string> right)
        {
            if (left.Count != right.Count)
            {
                return false;
            }

            for (int i = 0; i < left.Count; i++)
            {
                if (!string.Equals(left[i], right[i], StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
