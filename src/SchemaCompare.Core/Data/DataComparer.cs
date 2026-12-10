using System;
using System.Collections.Generic;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Data
{
    /// <summary>
    /// Compares the rows of one table. Both sides are put in the same key order and then walked
    /// together: a row only in the source has to be inserted into the target, a row only in the
    /// target has to be deleted, and a row in both with different values has to be updated.
    /// </summary>
    public sealed class DataComparer
    {
        private readonly DataCompareOptions _options;

        public DataComparer(DataCompareOptions options = null)
        {
            _options = options ?? new DataCompareOptions();
        }

        public TableDataResult CompareTable(
            TableSchema table,
            DataKeyChoice keys,
            IEnumerable<IDictionary<string, object>> sourceRows,
            IEnumerable<IDictionary<string, object>> targetRows)
        {
            if (table == null)
            {
                throw new ArgumentNullException("table");
            }

            if (keys == null || !keys.IsUsable)
            {
                return TableDataResult.Skipped(
                    table,
                    keys ?? DataKeyChoice.None("no key"),
                    keys == null ? "no key could be chosen" : keys.Reason);
            }

            var result = new TableDataResult(table, keys);
            List<string> comparedColumns = ComparedColumns(table, result);

            var source = Normalize(sourceRows);
            var target = Normalize(targetRows);

            source.Sort(delegate (Dictionary<string, object> left, Dictionary<string, object> right)
            {
                return CompareKeys(left, right, keys.Columns);
            });

            target.Sort(delegate (Dictionary<string, object> left, Dictionary<string, object> right)
            {
                return CompareKeys(left, right, keys.Columns);
            });

            int sourceIndex = 0;
            int targetIndex = 0;

            while (sourceIndex < source.Count || targetIndex < target.Count)
            {
                int comparison;
                if (sourceIndex >= source.Count)
                {
                    comparison = 1;
                }
                else if (targetIndex >= target.Count)
                {
                    comparison = -1;
                }
                else
                {
                    comparison = CompareKeys(source[sourceIndex], target[targetIndex], keys.Columns);
                }

                if (comparison < 0)
                {
                    if (_options.IncludeInserts)
                    {
                        result.Changes.Add(BuildInsert(table, keys, source[sourceIndex], comparedColumns));
                        result.InsertCount++;
                    }

                    sourceIndex++;
                    continue;
                }

                if (comparison > 0)
                {
                    if (_options.IncludeDeletes)
                    {
                        result.Changes.Add(BuildDelete(table, keys, target[targetIndex]));
                        result.DeleteCount++;
                    }

                    targetIndex++;
                    continue;
                }

                RowChange update = BuildUpdate(table, keys, source[sourceIndex], target[targetIndex], comparedColumns);
                if (update != null && _options.IncludeUpdates)
                {
                    result.Changes.Add(update);
                    result.UpdateCount++;
                }

                sourceIndex++;
                targetIndex++;
            }

            result.RowsCompared = Math.Max(source.Count, target.Count);

            if (result.ChangeCount > _options.MaxStatementsPerTable)
            {
                result.Notes.Add("only the first " + _options.MaxStatementsPerTable + " of " + result.ChangeCount
                    + " row changes are kept; raise the statement cap or compare a smaller slice");
                int overflow = result.ChangeCount - _options.MaxStatementsPerTable;
                result.Changes.RemoveRange(_options.MaxStatementsPerTable, overflow);
                Recount(result);
            }

            return result;
        }

        private static void Recount(TableDataResult result)
        {
            result.InsertCount = 0;
            result.UpdateCount = 0;
            result.DeleteCount = 0;
            foreach (RowChange change in result.Changes)
            {
                switch (change.Kind)
                {
                    case RowChangeKind.Insert:
                        result.InsertCount++;
                        break;
                    case RowChangeKind.Update:
                        result.UpdateCount++;
                        break;
                    default:
                        result.DeleteCount++;
                        break;
                }
            }
        }

        private List<string> ComparedColumns(TableSchema table, TableDataResult result)
        {
            var columns = new List<string>();
            foreach (ColumnSchema column in table.Columns)
            {
                if (_options.SkipComputedAndRowVersion && column.IsComputed)
                {
                    result.Notes.Add("column " + column.Name + " is computed and is not compared or scripted");
                    continue;
                }

                string type = (column.TypeName ?? string.Empty).ToLowerInvariant();
                if (type == "timestamp" || type == "rowversion")
                {
                    result.Notes.Add("column " + column.Name + " is a rowversion and is not compared or scripted");
                    continue;
                }

                if (column.IsIdentity)
                {
                    result.Notes.Add("column " + column.Name + " is an identity column, so its value is not scripted");
                    continue;
                }

                columns.Add(column.Name);
            }

            return columns;
        }

        private static List<Dictionary<string, object>> Normalize(IEnumerable<IDictionary<string, object>> rows)
        {
            var normalized = new List<Dictionary<string, object>>();
            if (rows == null)
            {
                return normalized;
            }

            foreach (IDictionary<string, object> row in rows)
            {
                var copy = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, object> pair in row)
                {
                    copy[pair.Key] = pair.Value;
                }

                normalized.Add(copy);
            }

            return normalized;
        }

        private static int CompareKeys(Dictionary<string, object> left, Dictionary<string, object> right, IReadOnlyList<string> keyColumns)
        {
            for (int i = 0; i < keyColumns.Count; i++)
            {
                object leftValue;
                object rightValue;
                left.TryGetValue(keyColumns[i], out leftValue);
                right.TryGetValue(keyColumns[i], out rightValue);

                int comparison = RowValueComparer.Compare(leftValue, rightValue);
                if (comparison != 0)
                {
                    return comparison;
                }
            }

            return 0;
        }

        private static RowChange BuildInsert(TableSchema table, DataKeyChoice keys, Dictionary<string, object> row, List<string> comparedColumns)
        {
            var change = new RowChange(RowChangeKind.Insert, table.Key, KeyValues(table, keys, row));
            foreach (string columnName in comparedColumns)
            {
                object value;
                row.TryGetValue(columnName, out value);
                change.Values.Add(new ColumnValue(columnName, value, TypeOf(table, columnName)));
            }

            return change;
        }

        private static RowChange BuildDelete(TableSchema table, DataKeyChoice keys, Dictionary<string, object> row)
        {
            return new RowChange(RowChangeKind.Delete, table.Key, KeyValues(table, keys, row));
        }

        private static RowChange BuildUpdate(
            TableSchema table,
            DataKeyChoice keys,
            Dictionary<string, object> sourceRow,
            Dictionary<string, object> targetRow,
            List<string> comparedColumns)
        {
            RowChange change = null;
            foreach (string columnName in comparedColumns)
            {
                object sourceValue;
                object targetValue;
                sourceRow.TryGetValue(columnName, out sourceValue);
                targetRow.TryGetValue(columnName, out targetValue);

                if (RowValueComparer.AreEqual(sourceValue, targetValue))
                {
                    continue;
                }

                if (change == null)
                {
                    change = new RowChange(RowChangeKind.Update, table.Key, KeyValues(table, keys, sourceRow));
                }

                change.Values.Add(new ColumnValue(columnName, sourceValue, TypeOf(table, columnName)));
            }

            return change;
        }

        private static List<ColumnValue> KeyValues(TableSchema table, DataKeyChoice keys, Dictionary<string, object> row)
        {
            var values = new List<ColumnValue>();
            foreach (string columnName in keys.Columns)
            {
                object value;
                row.TryGetValue(columnName, out value);
                values.Add(new ColumnValue(columnName, value, TypeOf(table, columnName)));
            }

            return values;
        }

        private static string TypeOf(TableSchema table, string columnName)
        {
            ColumnSchema column = table.FindColumn(columnName);
            return column == null ? null : column.TypeName;
        }
    }
}
