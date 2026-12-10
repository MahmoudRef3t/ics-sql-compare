using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Script;

namespace SchemaCompare.Core.Data
{
    public sealed class DataScriptOptions
    {
        /// <summary>Mark UPDATE statements as destructive too. Off by default: an update overwrites values.</summary>
        public bool MarkUpdatesDestructive { get; set; }

        /// <summary>Largest value written into a single literal.</summary>
        public int MaxValueBytes { get; set; } = 1000000;

        /// <summary>Only script this table (null scripts every table).</summary>
        public ObjectKey? OnlyTable { get; set; }
    }

    /// <summary>
    /// Turns row changes into the same statement list the schema script uses, so the UI treats both
    /// the same way: one row per statement, each with its own checkbox, destructive ones flagged.
    /// Deletes run children first, then inserts parents first, then updates.
    /// </summary>
    public static class DataScriptBuilder
    {
        public static List<ScriptStatement> Build(DataComparisonResult result, DataScriptOptions options = null)
        {
            options = options ?? new DataScriptOptions();
            var statements = new List<ScriptStatement>();
            if (result == null)
            {
                return statements;
            }

            var tables = new List<TableSchema>();
            foreach (TableDataResult table in result.Tables)
            {
                if (!table.IsSkipped && table.Table != null && table.ChangeCount > 0)
                {
                    tables.Add(table.Table);
                }
            }

            List<TableSchema> insertOrder = TableDependencyOrder.OrderForInsert(tables);
            List<TableSchema> deleteOrder = TableDependencyOrder.OrderForDelete(tables);
            var byKey = new Dictionary<ObjectKey, TableDataResult>();
            foreach (TableDataResult table in result.Tables)
            {
                if (table.Table != null)
                {
                    byKey[table.Table.Key] = table;
                }
            }

            int counter = 0;
            AppendKind(statements, byKey, deleteOrder, RowChangeKind.Delete, ExecutionPhase.DataDelete, options, ref counter);
            AppendKind(statements, byKey, insertOrder, RowChangeKind.Insert, ExecutionPhase.DataInsert, options, ref counter);
            AppendKind(statements, byKey, insertOrder, RowChangeKind.Update, ExecutionPhase.DataUpdate, options, ref counter);
            return statements;
        }

        private static void AppendKind(
            List<ScriptStatement> statements,
            Dictionary<ObjectKey, TableDataResult> byKey,
            List<TableSchema> order,
            RowChangeKind kind,
            ExecutionPhase phase,
            DataScriptOptions options,
            ref int counter)
        {
            foreach (TableSchema table in order)
            {
                if (options.OnlyTable.HasValue && !options.OnlyTable.Value.Equals(table.Key))
                {
                    continue;
                }

                TableDataResult data;
                if (!byKey.TryGetValue(table.Key, out data))
                {
                    continue;
                }

                foreach (RowChange change in data.Changes)
                {
                    if (change.Kind != kind)
                    {
                        continue;
                    }

                    counter++;
                    statements.Add(ToStatement(table, change, phase, options, counter));
                }
            }
        }

        private static ScriptStatement ToStatement(
            TableSchema table,
            RowChange change,
            ExecutionPhase phase,
            DataScriptOptions options,
            int order)
        {
            string qualified = SqlIdentifier.Qualify(table.Schema, table.Name);
            string reason;
            string sql;

            switch (change.Kind)
            {
                case RowChangeKind.Insert:
                    if (!TryBuildInsert(table, change, qualified, options, out sql, out reason))
                    {
                        return Manual(change, phase, order, reason);
                    }

                    return Statement(change, phase, order, sql, "insert row (" + change.KeyText + ") into " + table.FullName, false);

                case RowChangeKind.Update:
                    if (!TryBuildUpdate(table, change, qualified, options, out sql, out reason))
                    {
                        return Manual(change, phase, order, reason);
                    }

                    return Statement(
                        change,
                        phase,
                        order,
                        sql,
                        "update " + change.Values.Count + (change.Values.Count == 1 ? " column" : " columns")
                            + " of " + table.FullName + " row (" + change.KeyText + ")",
                        options.MarkUpdatesDestructive);

                default:
                    if (!TryBuildDelete(table, change, qualified, options, out sql, out reason))
                    {
                        return Manual(change, phase, order, reason);
                    }

                    return Statement(change, phase, order, sql, "delete row (" + change.KeyText + ") from " + table.FullName, true);
            }
        }

        private static ScriptStatement Statement(RowChange change, ExecutionPhase phase, int order, string sql, string description, bool destructive)
        {
            return new ScriptStatement
            {
                Order = order,
                Phase = phase,
                Sql = sql,
                Description = description,
                Object = change.Table,
                IsDestructive = destructive,
                IsSelected = true
            };
        }

        private static ScriptStatement Manual(RowChange change, ExecutionPhase phase, int order, string reason)
        {
            return new ScriptStatement
            {
                Order = order,
                Phase = phase,
                Sql = "-- cannot script this row automatically: " + reason,
                Description = "manual: " + change.Table.FullName + " row (" + change.KeyText + ")",
                Object = change.Table,
                IsManual = true,
                IsSelected = false
            };
        }

        private static bool TryBuildInsert(TableSchema table, RowChange change, string qualified, DataScriptOptions options, out string sql, out string reason)
        {
            sql = null;
            reason = null;

            if (change.Values.Count == 0)
            {
                sql = "INSERT INTO " + qualified + " DEFAULT VALUES;";
                return true;
            }

            var columns = new StringBuilder();
            var values = new StringBuilder();
            bool first = true;
            foreach (ColumnValue value in change.Values)
            {
                string literal;
                if (!SqlValueLiteral.TryFormat(value.Value, table.FindColumn(value.Column), options.MaxValueBytes, out literal, out reason))
                {
                    reason = value.Column + ": " + reason;
                    return false;
                }

                if (!first)
                {
                    columns.Append(", ");
                    values.Append(", ");
                }

                columns.Append(SqlIdentifier.Quote(value.Column));
                values.Append(literal);
                first = false;
            }

            sql = "INSERT INTO " + qualified + " (" + columns + ") VALUES (" + values + ");";
            return true;
        }

        private static bool TryBuildUpdate(TableSchema table, RowChange change, string qualified, DataScriptOptions options, out string sql, out string reason)
        {
            sql = null;
            reason = null;
            if (change.Values.Count == 0)
            {
                reason = "no columns differ";
                return false;
            }

            var assignments = new StringBuilder();
            bool first = true;
            foreach (ColumnValue value in change.Values)
            {
                string literal;
                if (!SqlValueLiteral.TryFormat(value.Value, table.FindColumn(value.Column), options.MaxValueBytes, out literal, out reason))
                {
                    reason = value.Column + ": " + reason;
                    return false;
                }

                if (!first)
                {
                    assignments.Append(", ");
                }

                assignments.Append(SqlIdentifier.Quote(value.Column)).Append(" = ").Append(literal);
                first = false;
            }

            string where;
            if (!TryBuildWhere(table, change, options, out where, out reason))
            {
                return false;
            }

            sql = "UPDATE " + qualified + " SET " + assignments + " WHERE " + where + ";";
            return true;
        }

        private static bool TryBuildDelete(TableSchema table, RowChange change, string qualified, DataScriptOptions options, out string sql, out string reason)
        {
            sql = null;
            reason = null;

            string where;
            if (!TryBuildWhere(table, change, options, out where, out reason))
            {
                return false;
            }

            sql = "DELETE FROM " + qualified + " WHERE " + where + ";";
            return true;
        }

        private static bool TryBuildWhere(TableSchema table, RowChange change, DataScriptOptions options, out string where, out string reason)
        {
            where = null;
            reason = null;

            if (change.KeyValues.Count == 0)
            {
                reason = "the row has no key values";
                return false;
            }

            var builder = new StringBuilder();
            bool first = true;
            foreach (ColumnValue key in change.KeyValues)
            {
                if (RowValueComparer.IsNull(key.Value))
                {
                    reason = "the key column " + key.Column + " is null, so the row cannot be matched safely";
                    return false;
                }

                string literal;
                if (!SqlValueLiteral.TryFormat(key.Value, table.FindColumn(key.Column), options.MaxValueBytes, out literal, out reason))
                {
                    reason = key.Column + ": " + reason;
                    return false;
                }

                if (!first)
                {
                    builder.Append(" AND ");
                }

                builder.Append(SqlIdentifier.Quote(key.Column)).Append(" = ").Append(literal);
                first = false;
            }

            where = builder.ToString();
            return true;
        }

        /// <summary>Counts the statements a human has to finish by hand.</summary>
        public static int CountManual(IEnumerable<ScriptStatement> statements)
        {
            int count = 0;
            foreach (ScriptStatement statement in statements)
            {
                if (statement.IsManual)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Header line used when the data script is written to its own file.</summary>
        public static string Describe(DataComparisonResult result)
        {
            if (result == null)
            {
                return "no data comparison";
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} row changes across {1} tables",
                result.TotalChanges,
                result.ComparedTableCount);
        }
    }
}
