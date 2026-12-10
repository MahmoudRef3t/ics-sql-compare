using System;
using System.Collections.Generic;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Script
{
    /// <summary>
    /// Sorts views, procedures and functions so a module is created after everything it reads and
    /// dropped before everything that reads it. Ties are broken alphabetically so the same input
    /// always produces the same script, and cycles (which SQL Server allows through deferred name
    /// resolution) fall back to alphabetical order instead of throwing.
    /// </summary>
    public static class DependencyOrderer
    {
        public static List<ProgrammableObjectSchema> OrderForCreation(IEnumerable<ProgrammableObjectSchema> objects)
        {
            return Sort(objects, false);
        }

        public static List<ProgrammableObjectSchema> OrderForDrop(IEnumerable<ProgrammableObjectSchema> objects)
        {
            return Sort(objects, true);
        }

        private static List<ProgrammableObjectSchema> Sort(IEnumerable<ProgrammableObjectSchema> objects, bool reverse)
        {
            var byName = new Dictionary<string, ProgrammableObjectSchema>(StringComparer.OrdinalIgnoreCase);
            var items = new List<ProgrammableObjectSchema>();
            foreach (ProgrammableObjectSchema item in objects)
            {
                items.Add(item);
                byName[item.FullName] = item;
            }

            items.Sort(delegate (ProgrammableObjectSchema left, ProgrammableObjectSchema right)
            {
                return string.Compare(left.FullName, right.FullName, StringComparison.OrdinalIgnoreCase);
            });

            // edge: dependency -> dependent
            var outgoing = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            var incomingCount = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (ProgrammableObjectSchema item in items)
            {
                if (!outgoing.ContainsKey(item.FullName))
                {
                    outgoing[item.FullName] = new List<string>();
                }

                if (!incomingCount.ContainsKey(item.FullName))
                {
                    incomingCount[item.FullName] = 0;
                }
            }

            foreach (ProgrammableObjectSchema item in items)
            {
                foreach (string dependency in item.Dependencies)
                {
                    ProgrammableObjectSchema dependencyObject;
                    if (!byName.TryGetValue(dependency, out dependencyObject))
                    {
                        continue;
                    }

                    if (string.Equals(dependencyObject.FullName, item.FullName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    outgoing[dependencyObject.FullName].Add(item.FullName);
                    incomingCount[item.FullName] = incomingCount[item.FullName] + 1;
                }
            }

            var ready = new List<string>();
            foreach (KeyValuePair<string, int> pair in incomingCount)
            {
                if (pair.Value == 0)
                {
                    ready.Add(pair.Key);
                }
            }

            ready.Sort(StringComparer.OrdinalIgnoreCase);
            var ordered = new List<ProgrammableObjectSchema>();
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
                    incomingCount[dependent] = incomingCount[dependent] - 1;
                    if (incomingCount[dependent] == 0 && !visited.Contains(dependent))
                    {
                        ready.Add(dependent);
                    }
                }

                ready.Sort(StringComparer.OrdinalIgnoreCase);
            }

            // Anything left is in a cycle: keep it deterministic and let SQL Server sort it out.
            foreach (ProgrammableObjectSchema item in items)
            {
                if (!visited.Contains(item.FullName))
                {
                    ordered.Add(item);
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
