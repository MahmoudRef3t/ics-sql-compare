using System;
using System.Collections.Generic;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Compare
{
    /// <summary>
    /// Compares two database schemas and reports every object that is missing, extra or different.
    /// The result is a flat list of objects with per-object change details; the script generator
    /// turns that list into ordered T-SQL.
    /// </summary>
    public sealed class SchemaComparer
    {
        private readonly ComparisonOptions _options;

        /// <summary>Which object types take part; everything outside it is skipped entirely.</summary>
        private SchemaScope Scope
        {
            get { return _options.Scope ?? SchemaScope.All(); }
        }

        public SchemaComparer(ComparisonOptions options = null)
        {
            _options = options ?? new ComparisonOptions();
        }

        public SchemaComparisonResult Compare(DatabaseSchema source, DatabaseSchema target)
        {
            if (source == null)
            {
                throw new ArgumentNullException("source");
            }

            if (target == null)
            {
                throw new ArgumentNullException("target");
            }

            var differences = new List<ObjectDifference>();

            // Indexes live inside a table, so the table pass still runs when only indexes are wanted.
            if (Scope.Tables || Scope.Indexes)
            {
                CompareTables(source, target, differences);
            }

            if (Scope.NeedsProgrammableObjects)
            {
                CompareProgrammableObjects(source, target, differences);
            }

            if (Scope.Sequences)
            {
                CompareSequences(source, target, differences);
            }

            if (Scope.Synonyms)
            {
                CompareSynonyms(source, target, differences);
            }

            return new SchemaComparisonResult(source, target, differences);
        }

        // ---------------------------------------------------------------- tables

        private void CompareTables(DatabaseSchema source, DatabaseSchema target, List<ObjectDifference> differences)
        {
            Dictionary<string, TableSchema> targetTables = IndexTables(target.Tables);
            Dictionary<string, TableSchema> sourceTables = IndexTables(source.Tables);

            foreach (TableSchema table in source.Tables)
            {
                TableSchema counterpart;
                if (!targetTables.TryGetValue(NameKey(table.Schema, table.Name), out counterpart))
                {
                    if (Scope.Tables)
                    {
                        differences.Add(CreateMissingObject(table.Key, "Table", DifferenceKind.SourceOnly));
                    }

                    continue;
                }

                differences.Add(CompareTable(table, counterpart));
            }

            if (!Scope.Tables)
            {
                return;
            }

            foreach (TableSchema table in target.Tables)
            {
                if (!sourceTables.ContainsKey(NameKey(table.Schema, table.Name)))
                {
                    differences.Add(CreateMissingObject(table.Key, "Table", DifferenceKind.TargetOnly));
                }
            }
        }

        private ObjectDifference CompareTable(TableSchema source, TableSchema target)
        {
            var details = new List<ChangeDetail>();
            if (Scope.Tables)
            {
                CompareColumns(source, target, details);
            }

            if (Scope.Indexes && _options.CompareIndexes)
            {
                CompareIndexes(source, target, details);
            }

            if (Scope.Tables && _options.CompareCheckConstraints)
            {
                CompareCheckConstraints(source, target, details);
            }

            if (Scope.Tables && _options.CompareForeignKeys)
            {
                CompareForeignKeys(source, target, details);
            }

            return new ObjectDifference
            {
                Key = source.Key,
                ObjectTypeLabel = "Table",
                Kind = details.Count == 0 ? DifferenceKind.Identical : DifferenceKind.Modified,
                Details = details
            };
        }

        private void CompareColumns(TableSchema source, TableSchema target, List<ChangeDetail> details)
        {
            Dictionary<string, ColumnSchema> sourceColumns = IndexColumns(source);
            Dictionary<string, ColumnSchema> targetColumns = IndexColumns(target);

            foreach (ColumnSchema column in source.Columns)
            {
                ColumnSchema other;
                if (!targetColumns.TryGetValue(column.Name, out other))
                {
                    details.Add(new ChangeDetail
                    {
                        Type = ChangeType.Add,
                        Scope = ChangeScope.Column,
                        Name = column.Name,
                        SourceValue = DescribeColumn(column),
                        Note = "column exists only in source"
                    });
                    continue;
                }

                AddProperty(details, ChangeScope.Column, column.Name, "Type", column.TypeDisplay, other.TypeDisplay);
                AddProperty(
                    details,
                    ChangeScope.Column,
                    column.Name,
                    "Nullability",
                    column.IsNullable ? "NULL" : "NOT NULL",
                    other.IsNullable ? "NULL" : "NOT NULL");
                AddProperty(
                    details,
                    ChangeScope.Column,
                    column.Name,
                    "Identity",
                    column.IsIdentity ? "IDENTITY" : "not identity",
                    other.IsIdentity ? "IDENTITY" : "not identity");

                if (column.IsComputed || other.IsComputed)
                {
                    AddProperty(
                        details,
                        ChangeScope.Column,
                        column.Name,
                        "Computed",
                        DefinitionNormalizer.NormalizeExpression(column.ComputedDefinition, _options),
                        DefinitionNormalizer.NormalizeExpression(other.ComputedDefinition, _options));
                }

                if (_options.CompareDefaults)
                {
                    AddProperty(
                        details,
                        ChangeScope.Column,
                        column.Name,
                        "Default",
                        DefinitionNormalizer.NormalizeExpression(column.DefaultDefinition, _options),
                        DefinitionNormalizer.NormalizeExpression(other.DefaultDefinition, _options));
                }

                if (!_options.IgnoreCollation)
                {
                    AddProperty(details, ChangeScope.Column, column.Name, "Collation", column.CollationName, other.CollationName);
                }

                if (!_options.IgnoreColumnOrder && column.Ordinal != other.Ordinal)
                {
                    details.Add(new ChangeDetail
                    {
                        Type = ChangeType.Modify,
                        Scope = ChangeScope.Column,
                        Name = column.Name,
                        Property = "Order",
                        SourceValue = column.Ordinal.ToString(),
                        TargetValue = other.Ordinal.ToString(),
                        RequiresManualIntervention = true,
                        Note = "column order differs; SQL Server cannot reorder columns in place"
                    });
                }
            }

            foreach (ColumnSchema column in target.Columns)
            {
                if (!sourceColumns.ContainsKey(column.Name))
                {
                    details.Add(new ChangeDetail
                    {
                        Type = ChangeType.Remove,
                        Scope = ChangeScope.Column,
                        Name = column.Name,
                        TargetValue = DescribeColumn(column),
                        Note = "column exists only in target"
                    });
                }
            }
        }

        private void CompareIndexes(TableSchema source, TableSchema target, List<ChangeDetail> details)
        {
            Dictionary<string, IndexSchema> sourceIndexes = IndexByName(source.Indexes);
            Dictionary<string, IndexSchema> targetIndexes = IndexByName(target.Indexes);

            foreach (IndexSchema index in source.Indexes)
            {
                IndexSchema other;
                if (!targetIndexes.TryGetValue(index.Name, out other))
                {
                    details.Add(new ChangeDetail
                    {
                        Type = ChangeType.Add,
                        Scope = ChangeScope.Index,
                        Name = index.Name,
                        SourceValue = DescribeIndex(index),
                        Note = index.IsConstraintBacked ? "constraint missing in target" : "index missing in target"
                    });
                    continue;
                }

                AddProperty(details, ChangeScope.Index, index.Name, "KeyColumns", index.KeySignature, other.KeySignature);
                AddProperty(details, ChangeScope.Index, index.Name, "IsUnique", index.IsUnique ? "UNIQUE" : "not unique", other.IsUnique ? "UNIQUE" : "not unique");
                AddProperty(details, ChangeScope.Index, index.Name, "Type", index.TypeDescription, other.TypeDescription);
                AddProperty(details, ChangeScope.Index, index.Name, "IncludedColumns", index.IncludedSignature, other.IncludedSignature);
                AddProperty(
                    details,
                    ChangeScope.Index,
                    index.Name,
                    "Filter",
                    DefinitionNormalizer.NormalizeExpression(index.FilterDefinition, _options),
                    DefinitionNormalizer.NormalizeExpression(other.FilterDefinition, _options));
            }

            foreach (IndexSchema index in target.Indexes)
            {
                if (!sourceIndexes.ContainsKey(index.Name))
                {
                    details.Add(new ChangeDetail
                    {
                        Type = ChangeType.Remove,
                        Scope = ChangeScope.Index,
                        Name = index.Name,
                        TargetValue = DescribeIndex(index),
                        Note = index.IsConstraintBacked ? "constraint exists only in target" : "index exists only in target"
                    });
                }
            }
        }

        private void CompareCheckConstraints(TableSchema source, TableSchema target, List<ChangeDetail> details)
        {
            Dictionary<string, CheckConstraintSchema> sourceChecks = IndexChecks(source.CheckConstraints);
            Dictionary<string, CheckConstraintSchema> targetChecks = IndexChecks(target.CheckConstraints);

            foreach (CheckConstraintSchema check in source.CheckConstraints)
            {
                CheckConstraintSchema other;
                if (!targetChecks.TryGetValue(check.Name, out other))
                {
                    details.Add(new ChangeDetail
                    {
                        Type = ChangeType.Add,
                        Scope = ChangeScope.CheckConstraint,
                        Name = check.Name,
                        SourceValue = check.Definition,
                        Note = "check constraint missing in target"
                    });
                    continue;
                }

                AddProperty(
                    details,
                    ChangeScope.CheckConstraint,
                    check.Name,
                    "Definition",
                    DefinitionNormalizer.NormalizeExpression(check.Definition, _options),
                    DefinitionNormalizer.NormalizeExpression(other.Definition, _options));
            }

            foreach (CheckConstraintSchema check in target.CheckConstraints)
            {
                if (!sourceChecks.ContainsKey(check.Name))
                {
                    details.Add(new ChangeDetail
                    {
                        Type = ChangeType.Remove,
                        Scope = ChangeScope.CheckConstraint,
                        Name = check.Name,
                        TargetValue = check.Definition,
                        Note = "check constraint exists only in target"
                    });
                }
            }
        }

        private void CompareForeignKeys(TableSchema source, TableSchema target, List<ChangeDetail> details)
        {
            Dictionary<string, ForeignKeySchema> sourceKeys = IndexForeignKeys(source.ForeignKeys);
            Dictionary<string, ForeignKeySchema> targetKeys = IndexForeignKeys(target.ForeignKeys);

            foreach (ForeignKeySchema key in source.ForeignKeys)
            {
                ForeignKeySchema other;
                if (!targetKeys.TryGetValue(key.Name, out other))
                {
                    details.Add(new ChangeDetail
                    {
                        Type = ChangeType.Add,
                        Scope = ChangeScope.ForeignKey,
                        Name = key.Name,
                        SourceValue = key.Signature,
                        Note = "foreign key missing in target"
                    });
                    continue;
                }

                AddProperty(details, ChangeScope.ForeignKey, key.Name, "Signature", key.Signature, other.Signature);
            }

            foreach (ForeignKeySchema key in target.ForeignKeys)
            {
                if (!sourceKeys.ContainsKey(key.Name))
                {
                    details.Add(new ChangeDetail
                    {
                        Type = ChangeType.Remove,
                        Scope = ChangeScope.ForeignKey,
                        Name = key.Name,
                        TargetValue = key.Signature,
                        Note = "foreign key exists only in target"
                    });
                }
            }
        }

        // ------------------------------------------------------- programmable

        private void CompareProgrammableObjects(DatabaseSchema source, DatabaseSchema target, List<ObjectDifference> differences)
        {
            var sourceMap = new Dictionary<ObjectKey, ProgrammableObjectSchema>();
            foreach (ProgrammableObjectSchema item in source.ProgrammableObjects)
            {
                sourceMap[item.Key] = item;
            }

            var targetMap = new Dictionary<ObjectKey, ProgrammableObjectSchema>();
            foreach (ProgrammableObjectSchema item in target.ProgrammableObjects)
            {
                targetMap[item.Key] = item;
            }

            foreach (ProgrammableObjectSchema item in source.ProgrammableObjects)
            {
                if (!Scope.Includes(item.Kind))
                {
                    continue;
                }

                ProgrammableObjectSchema other;
                if (!targetMap.TryGetValue(item.Key, out other))
                {
                    differences.Add(CreateMissingObject(item.Key, Label(item.Kind), DifferenceKind.SourceOnly));
                    continue;
                }

                var details = new List<ChangeDetail>();
                string left = DefinitionNormalizer.Normalize(item.Definition, _options);
                string right = DefinitionNormalizer.Normalize(other.Definition, _options);
                if (!string.Equals(left, right, StringComparison.Ordinal))
                {
                    int changedLines = DefinitionNormalizer.CountChangedLines(item.Definition, other.Definition, _options);
                    details.Add(new ChangeDetail
                    {
                        Type = ChangeType.Modify,
                        Scope = ChangeScope.Definition,
                        Name = item.FullName,
                        Property = "Definition",
                        Note = changedLines + " line(s) differ"
                    });
                }

                if (!string.IsNullOrEmpty(item.ParentTable)
                    && !string.Equals(item.ParentTable, other.ParentTable, StringComparison.OrdinalIgnoreCase))
                {
                    details.Add(new ChangeDetail
                    {
                        Type = ChangeType.Modify,
                        Scope = ChangeScope.Object,
                        Name = item.FullName,
                        Property = "ParentTable",
                        SourceValue = item.ParentTable,
                        TargetValue = other.ParentTable,
                        RequiresManualIntervention = true,
                        Note = "trigger moved to another table; drop and recreate it by hand"
                    });
                }

                differences.Add(new ObjectDifference
                {
                    Key = item.Key,
                    ObjectTypeLabel = Label(item.Kind),
                    Kind = details.Count == 0 ? DifferenceKind.Identical : DifferenceKind.Modified,
                    Details = details
                });
            }

            foreach (ProgrammableObjectSchema item in target.ProgrammableObjects)
            {
                if (!Scope.Includes(item.Kind))
                {
                    continue;
                }

                if (!sourceMap.ContainsKey(item.Key))
                {
                    differences.Add(CreateMissingObject(item.Key, Label(item.Kind), DifferenceKind.TargetOnly));
                }
            }
        }

        private void CompareSequences(DatabaseSchema source, DatabaseSchema target, List<ObjectDifference> differences)
        {
            var targetMap = new Dictionary<ObjectKey, SequenceSchema>();
            foreach (SequenceSchema item in target.Sequences)
            {
                targetMap[item.Key] = item;
            }

            var sourceMap = new Dictionary<ObjectKey, SequenceSchema>();
            foreach (SequenceSchema item in source.Sequences)
            {
                sourceMap[item.Key] = item;
            }

            foreach (SequenceSchema item in source.Sequences)
            {
                SequenceSchema other;
                if (!targetMap.TryGetValue(item.Key, out other))
                {
                    differences.Add(CreateMissingObject(item.Key, "Sequence", DifferenceKind.SourceOnly));
                    continue;
                }

                var details = new List<ChangeDetail>();
                AddProperty(details, ChangeScope.Sequence, item.Name, "Definition", item.Signature, other.Signature);
                differences.Add(new ObjectDifference
                {
                    Key = item.Key,
                    ObjectTypeLabel = "Sequence",
                    Kind = details.Count == 0 ? DifferenceKind.Identical : DifferenceKind.Modified,
                    Details = details
                });
            }

            foreach (SequenceSchema item in target.Sequences)
            {
                if (!sourceMap.ContainsKey(item.Key))
                {
                    differences.Add(CreateMissingObject(item.Key, "Sequence", DifferenceKind.TargetOnly));
                }
            }
        }

        private void CompareSynonyms(DatabaseSchema source, DatabaseSchema target, List<ObjectDifference> differences)
        {
            var targetMap = new Dictionary<ObjectKey, SynonymSchema>();
            foreach (SynonymSchema item in target.Synonyms)
            {
                targetMap[item.Key] = item;
            }

            var sourceMap = new Dictionary<ObjectKey, SynonymSchema>();
            foreach (SynonymSchema item in source.Synonyms)
            {
                sourceMap[item.Key] = item;
            }

            foreach (SynonymSchema item in source.Synonyms)
            {
                SynonymSchema other;
                if (!targetMap.TryGetValue(item.Key, out other))
                {
                    differences.Add(CreateMissingObject(item.Key, "Synonym", DifferenceKind.SourceOnly));
                    continue;
                }

                var details = new List<ChangeDetail>();
                AddProperty(details, ChangeScope.Synonym, item.Name, "BaseObject", item.BaseObjectName, other.BaseObjectName);
                differences.Add(new ObjectDifference
                {
                    Key = item.Key,
                    ObjectTypeLabel = "Synonym",
                    Kind = details.Count == 0 ? DifferenceKind.Identical : DifferenceKind.Modified,
                    Details = details
                });
            }

            foreach (SynonymSchema item in target.Synonyms)
            {
                if (!sourceMap.ContainsKey(item.Key))
                {
                    differences.Add(CreateMissingObject(item.Key, "Synonym", DifferenceKind.TargetOnly));
                }
            }
        }

        // -------------------------------------------------------------- helpers

        private void AddProperty(
            List<ChangeDetail> details,
            ChangeScope scope,
            string name,
            string property,
            string sourceValue,
            string targetValue)
        {
            string left = sourceValue ?? string.Empty;
            string right = targetValue ?? string.Empty;
            if (string.Equals(left, right, StringComparison.Ordinal))
            {
                return;
            }

            details.Add(new ChangeDetail
            {
                Type = ChangeType.Modify,
                Scope = scope,
                Name = name,
                Property = property,
                SourceValue = sourceValue,
                TargetValue = targetValue
            });
        }

        private ObjectDifference CreateMissingObject(ObjectKey key, string label, DifferenceKind kind)
        {
            var difference = new ObjectDifference
            {
                Key = key,
                ObjectTypeLabel = label,
                Kind = kind
            };
            difference.Details.Add(new ChangeDetail
            {
                Type = kind == DifferenceKind.SourceOnly ? ChangeType.Add : ChangeType.Remove,
                Scope = ChangeScope.Object,
                Name = key.FullName,
                Note = kind == DifferenceKind.SourceOnly ? "object exists only in source" : "object exists only in target"
            });
            return difference;
        }

        private static Dictionary<string, TableSchema> IndexTables(IEnumerable<TableSchema> tables)
        {
            var map = new Dictionary<string, TableSchema>(StringComparer.OrdinalIgnoreCase);
            foreach (TableSchema table in tables)
            {
                map[NameKey(table.Schema, table.Name)] = table;
            }

            return map;
        }

        private static Dictionary<string, ColumnSchema> IndexColumns(TableSchema table)
        {
            var map = new Dictionary<string, ColumnSchema>(StringComparer.OrdinalIgnoreCase);
            foreach (ColumnSchema column in table.Columns)
            {
                map[column.Name] = column;
            }

            return map;
        }

        private static Dictionary<string, IndexSchema> IndexByName(IEnumerable<IndexSchema> indexes)
        {
            var map = new Dictionary<string, IndexSchema>(StringComparer.OrdinalIgnoreCase);
            foreach (IndexSchema index in indexes)
            {
                map[index.Name] = index;
            }

            return map;
        }

        private static Dictionary<string, CheckConstraintSchema> IndexChecks(IEnumerable<CheckConstraintSchema> checks)
        {
            var map = new Dictionary<string, CheckConstraintSchema>(StringComparer.OrdinalIgnoreCase);
            foreach (CheckConstraintSchema check in checks)
            {
                map[check.Name] = check;
            }

            return map;
        }

        private static Dictionary<string, ForeignKeySchema> IndexForeignKeys(IEnumerable<ForeignKeySchema> keys)
        {
            var map = new Dictionary<string, ForeignKeySchema>(StringComparer.OrdinalIgnoreCase);
            foreach (ForeignKeySchema key in keys)
            {
                map[key.Name] = key;
            }

            return map;
        }

        private static string NameKey(string schema, string name)
        {
            return (schema ?? string.Empty) + "." + (name ?? string.Empty);
        }

        private static string DescribeColumn(ColumnSchema column)
        {
            string text = column.TypeDisplay + (column.IsNullable ? " NULL" : " NOT NULL");
            if (column.IsIdentity)
            {
                text += " IDENTITY";
            }

            if (column.HasDefault)
            {
                text += " DEFAULT " + column.DefaultDefinition;
            }

            return text;
        }

        private static string DescribeIndex(IndexSchema index)
        {
            string text = (index.TypeDescription ?? "NONCLUSTERED") + (index.IsUnique ? " UNIQUE" : string.Empty) + " (" + index.KeySignature + ")";
            if (index.IncludedColumns != null && index.IncludedColumns.Count > 0)
            {
                text += " INCLUDE (" + index.IncludedSignature + ")";
            }

            return text;
        }

        public static string Label(ObjectKind kind)
        {
            switch (kind)
            {
                case ObjectKind.Table:
                    return "Table";
                case ObjectKind.View:
                    return "View";
                case ObjectKind.StoredProcedure:
                    return "Stored Procedure";
                case ObjectKind.ScalarFunction:
                    return "Scalar Function";
                case ObjectKind.InlineTableFunction:
                    return "Inline Table Function";
                case ObjectKind.TableValuedFunction:
                    return "Table Function";
                case ObjectKind.Trigger:
                    return "Trigger";
                case ObjectKind.Sequence:
                    return "Sequence";
                case ObjectKind.Synonym:
                    return "Synonym";
                default:
                    return kind.ToString();
            }
        }
    }
}
