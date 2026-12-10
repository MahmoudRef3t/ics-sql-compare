using System;
using System.Collections.Generic;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Data
{
    /// <summary>
    /// Orders tables so foreign keys are satisfied: a referenced table comes before the table that
    /// points at it. Deletes run the other way round. Cycles fall back to alphabetical order, which
    /// SQL Server allows when the keys are created after the data.
    /// </summary>
    public static class TableDependencyOrder
    {
        public static List<TableSchema> OrderForInsert(IEnumerable<TableSchema> tables)
        {
            return Sort(tables, false);
        }

        public static List<TableSchema> OrderForDelete(IEnumerable<TableSchema> tables)
        {
            return Sort(tables, true);
        }

        private static List<TableSchema> Sort(IEnumerable<TableSchema> tables, bool reverse)
        {
            var items = new List<TableSchema>();
            var byName = new Dictionary<string, TableSchema>(StringComparer.OrdinalIgnoreCase);
            foreach (TableSchema table in tables)
            {
                items.Add(table);
                byName[table.FullName] = table;
            }

            items.Sort(delegate (TableSchema left, TableSchema right)
            {
                return string.Compare(left.FullName, right.FullName, StringComparison.OrdinalIgnoreCase);
            });

            var outgoing = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            var incoming = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (TableSchema table in items)
            {
                if (!outgoing.ContainsKey(table.FullName))
                {
                    outgoing[table.FullName] = new List<string>();
                }

                if (!incoming.ContainsKey(table.FullName))
                {
                    incoming[table.FullName] = 0;
                }
            }

            foreach (TableSchema table in items)
            {
                foreach (ForeignKeySchema foreignKey in table.ForeignKeys)
                {
                    string referenced = string.IsNullOrEmpty(foreignKey.ReferencedSchema)
                        ? foreignKey.ReferencedTable
                        : foreignKey.ReferencedSchema + "." + foreignKey.ReferencedTable;

                    if (!byName.ContainsKey(referenced))
                    {
                        continue;
                    }

                    if (string.Equals(referenced, table.FullName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    outgoing[referenced].Add(table.FullName);
                    incoming[table.FullName] = incoming[table.FullName] + 1;
                }
            }

            var ready = new List<string>();
            foreach (KeyValuePair<string, int> pair in incoming)
            {
                if (pair.Value == 0)
                {
                    ready.Add(pair.Key);
                }
            }

            ready.Sort(StringComparer.OrdinalIgnoreCase);
            var ordered = new List<TableSchema>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            while (ready.Count > 0)
            {
                string current = ready[0];
                ready.RemoveAt(0);
                if (!visited.Add(current))
                {
                    continue;
                }

                ordered.Add(byName[current]);

                List<string> dependents;
                if (!outgoing.TryGetValue(current, out dependents))
                {
                    continue;
                }

                foreach (string dependent in dependents)
                {
                    incoming[dependent] = incoming[dependent] - 1;
                    if (incoming[dependent] == 0 && !visited.Contains(dependent))
                    {
                        ready.Add(dependent);
                    }
                }

                ready.Sort(StringComparer.OrdinalIgnoreCase);
            }

            foreach (TableSchema table in items)
            {
                if (!visited.Contains(table.FullName))
                {
                    ordered.Add(table);
                }
            }

            if (reverse)
            {
                ordered.Reverse();
            }

            return ordered;
        }
    }
}
