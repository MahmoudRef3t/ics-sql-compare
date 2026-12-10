using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Script
{
    /// <summary>
    /// Turns a comparison result into an ordered, editable list of statements.
    /// Nothing here runs anything: the caller shows the list, lets the user tick statements off,
    /// and only then executes what is still selected.
    /// </summary>
    public sealed class SyncScriptGenerator
    {
        private static readonly Regex ModuleHeader = new Regex(
            @"^\s*(CREATE\s+OR\s+ALTER|CREATE|ALTER)\s+",
            RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant);

        private readonly SyncScriptOptions _options;
        private readonly List<ScriptStatement> _statements = new List<ScriptStatement>();
        private int _counter;

        public SyncScriptGenerator(SyncScriptOptions options = null)
        {
            _options = options ?? new SyncScriptOptions();
        }

        public List<ScriptStatement> Generate(SchemaComparisonResult result, IEnumerable<ObjectKey> selection = null)
        {
            if (result == null)
            {
                throw new ArgumentNullException("result");
            }

            _statements.Clear();
            _counter = 0;

            HashSet<ObjectKey> selected = selection == null ? null : new HashSet<ObjectKey>(selection);
            var programmableCreates = new List<ProgrammableObjectSchema>();
            var programmableDrops = new List<ProgrammableObjectSchema>();
            var skippedDestructive = new List<string>();

            foreach (ObjectDifference difference in result.Differences)
            {
                if (difference.Kind == DifferenceKind.Identical)
                {
                    continue;
                }

                if (selected != null && !selected.Contains(difference.Key))
                {
                    continue;
                }

                ObjectKey key = difference.Key;
                switch (key.Kind)
                {
                    case ObjectKind.Table:
                        GenerateTableChanges(result, difference, skippedDestructive);
                        break;

                    case ObjectKind.Sequence:
                        GenerateSequenceChanges(result, difference, skippedDestructive);
                        break;

                    case ObjectKind.Synonym:
                        GenerateSynonymChanges(result, difference, skippedDestructive);
                        break;

                    default:
                        CollectProgrammableChanges(result, difference, programmableCreates, programmableDrops);
                        break;
                }
            }

            foreach (ProgrammableObjectSchema item in DependencyOrderer.OrderForCreation(programmableCreates))
            {
                string label = SchemaComparer.Label(item.Kind).ToLowerInvariant();
                Add(
                    ExecutionPhase.CreateOrAlterProgrammableObjects,
                    BuildCreateOrAlter(item),
                    "create or alter " + label + " " + item.FullName,
                    item.Key);
            }

            foreach (ProgrammableObjectSchema item in DependencyOrderer.OrderForDrop(programmableDrops))
            {
                string label = SchemaComparer.Label(item.Kind).ToLowerInvariant();
                AddDrop(
                    ExecutionPhase.DropProgrammableObjects,
                    TableScriptBuilder.DropProgrammableObject(item.Kind, item.Schema, item.Name),
                    "drop " + label + " " + item.FullName,
                    item.Key,
                    skippedDestructive);
            }

            if (skippedDestructive.Count > 0)
            {
                Add(
                    ExecutionPhase.DropForeignKeys,
                    "-- MANUAL: destructive statements are disabled in the options. Not scripted: "
                        + string.Join("; ", skippedDestructive.ToArray()),
                    "destructive statements were not scripted",
                    null,
                    false,
                    true);
            }

            _statements.Sort(delegate (ScriptStatement left, ScriptStatement right)
            {
                return left.Order.CompareTo(right.Order);
            });

            for (int position = 0; position < _statements.Count; position++)
            {
                _statements[position].Order = position + 1;
            }

            return new List<ScriptStatement>(_statements);
        }

        // ------------------------------------------------------------- tables

        private void GenerateTableChanges(SchemaComparisonResult result, ObjectDifference difference, List<string> skipped)
        {
            ObjectKey key = difference.Key;
            TableSchema sourceTable = result.Source.FindTable(key.Schema, key.Name);
            TableSchema targetTable = result.Target.FindTable(key.Schema, key.Name);

            if (difference.Kind == DifferenceKind.SourceOnly && sourceTable != null)
            {
                Add(ExecutionPhase.CreateTables, TableScriptBuilder.CreateTable(sourceTable), "create table " + sourceTable.FullName, key);
                foreach (IndexSchema index in sourceTable.Indexes)
                {
                    if (!index.IsConstraintBacked)
                    {
                        AddIndexCreate(sourceTable, index, key);
                    }
                }

                foreach (ForeignKeySchema foreignKey in sourceTable.ForeignKeys)
                {
                    Add(ExecutionPhase.AddForeignKeys, TableScriptBuilder.AddForeignKey(sourceTable, foreignKey), "add foreign key " + foreignKey.Name + " on " + sourceTable.FullName, key);
                }

                return;
            }

            if (difference.Kind == DifferenceKind.TargetOnly && targetTable != null)
            {
                AddDrop(ExecutionPhase.DropTables, TableScriptBuilder.DropTable(targetTable), "drop table " + targetTable.FullName, key, skipped);
                return;
            }

            if (sourceTable == null || targetTable == null)
            {
                return;
            }

            var columnGroups = new Dictionary<string, List<ChangeDetail>>(StringComparer.OrdinalIgnoreCase);
            var indexDetails = new List<ChangeDetail>();
            var checkDetails = new List<ChangeDetail>();
            var foreignKeyDetails = new List<ChangeDetail>();

            foreach (ChangeDetail detail in difference.Details)
            {
                switch (detail.Scope)
                {
                    case ChangeScope.Column:
                        List<ChangeDetail> bucket;
                        if (!columnGroups.TryGetValue(detail.Name, out bucket))
                        {
                            bucket = new List<ChangeDetail>();
                            columnGroups[detail.Name] = bucket;
                        }

                        bucket.Add(detail);
                        break;
                    case ChangeScope.Index:
                        indexDetails.Add(detail);
                        break;
                    case ChangeScope.CheckConstraint:
                        checkDetails.Add(detail);
                        break;
                    case ChangeScope.ForeignKey:
                        foreignKeyDetails.Add(detail);
                        break;
                    default:
                        if (!string.IsNullOrEmpty(detail.Note))
                        {
                            AddManual(detail.Note, key);
                        }

                        break;
                }
            }

            var columnNames = new List<string>(columnGroups.Keys);
            columnNames.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string columnName in columnNames)
            {
                GenerateColumnChanges(sourceTable, targetTable, columnName, columnGroups[columnName], key, skipped);
            }

            foreach (ChangeDetail detail in indexDetails)
            {
                IndexSchema sourceIndex = sourceTable.FindIndex(detail.Name);
                IndexSchema targetIndex = targetTable.FindIndex(detail.Name);
                if (detail.Type == ChangeType.Add && sourceIndex != null)
                {
                    AddIndexCreate(sourceTable, sourceIndex, key);
                }
                else if (detail.Type == ChangeType.Remove && targetIndex != null)
                {
                    AddIndexDrop(targetTable, targetIndex, key, skipped);
                }
                else if (detail.Type == ChangeType.Modify)
                {
                    if (targetIndex != null)
                    {
                        AddIndexDrop(targetTable, targetIndex, key, skipped);
                    }

                    if (sourceIndex != null)
                    {
                        AddIndexCreate(sourceTable, sourceIndex, key);
                    }
                }
            }

            foreach (ChangeDetail detail in checkDetails)
            {
                CheckConstraintSchema sourceCheck = sourceTable.FindCheck(detail.Name);
                CheckConstraintSchema targetCheck = targetTable.FindCheck(detail.Name);
                if (detail.Type == ChangeType.Add && sourceCheck != null)
                {
                    Add(ExecutionPhase.CreateIndexesAndConstraints, TableScriptBuilder.AddCheck(sourceTable, sourceCheck), "add check constraint " + sourceCheck.Name, key);
                }
                else if (detail.Type == ChangeType.Remove && targetCheck != null)
                {
                    AddDrop(ExecutionPhase.DropIndexesAndConstraints, TableScriptBuilder.DropConstraint(targetTable, targetCheck.Name), "drop check constraint " + targetCheck.Name, key, skipped);
                }
                else if (detail.Type == ChangeType.Modify)
                {
                    if (targetCheck != null)
                    {
                        AddDrop(ExecutionPhase.DropIndexesAndConstraints, TableScriptBuilder.DropConstraint(targetTable, targetCheck.Name), "drop check constraint " + targetCheck.Name, key, skipped);
                    }

                    if (sourceCheck != null)
                    {
                        Add(ExecutionPhase.CreateIndexesAndConstraints, TableScriptBuilder.AddCheck(sourceTable, sourceCheck), "add check constraint " + sourceCheck.Name, key);
                    }
                }
            }

            foreach (ChangeDetail detail in foreignKeyDetails)
            {
                ForeignKeySchema sourceKey = sourceTable.FindForeignKey(detail.Name);
                ForeignKeySchema targetKey = targetTable.FindForeignKey(detail.Name);
                if (detail.Type == ChangeType.Add && sourceKey != null)
                {
                    Add(ExecutionPhase.AddForeignKeys, TableScriptBuilder.AddForeignKey(sourceTable, sourceKey), "add foreign key " + sourceKey.Name + " on " + sourceTable.FullName, key);
                }
                else if (detail.Type == ChangeType.Remove && targetKey != null)
                {
                    AddDrop(ExecutionPhase.DropForeignKeys, TableScriptBuilder.DropForeignKey(targetTable, targetKey), "drop foreign key " + targetKey.Name + " on " + targetTable.FullName, key, skipped);
                }
                else if (detail.Type == ChangeType.Modify)
                {
                    if (targetKey != null)
                    {
                        AddDrop(ExecutionPhase.DropForeignKeys, TableScriptBuilder.DropForeignKey(targetTable, targetKey), "drop foreign key " + targetKey.Name + " on " + targetTable.FullName, key, skipped);
                    }

                    if (sourceKey != null)
                    {
                        Add(ExecutionPhase.AddForeignKeys, TableScriptBuilder.AddForeignKey(sourceTable, sourceKey), "add foreign key " + sourceKey.Name + " on " + sourceTable.FullName, key);
                    }
                }
            }
        }

        private void GenerateColumnChanges(
            TableSchema sourceTable,
            TableSchema targetTable,
            string columnName,
            List<ChangeDetail> details,
            ObjectKey key,
            List<string> skipped)
        {
            bool added = false;
            bool removed = false;
            var properties = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ChangeDetail detail in details)
            {
                if (detail.Type == ChangeType.Add)
                {
                    added = true;
                }
                else if (detail.Type == ChangeType.Remove)
                {
                    removed = true;
                }

                if (!string.IsNullOrEmpty(detail.Property))
                {
                    properties.Add(detail.Property);
                }
            }

            ColumnSchema sourceColumn = sourceTable.FindColumn(columnName);
            ColumnSchema targetColumn = targetTable.FindColumn(columnName);

            if (added && sourceColumn != null)
            {
                Add(ExecutionPhase.AlterTables, TableScriptBuilder.AddColumn(sourceTable, sourceColumn), "add column " + columnName + " to " + sourceTable.FullName, key);
                return;
            }

            if (removed && targetColumn != null)
            {
                AddDrop(ExecutionPhase.AlterTables, TableScriptBuilder.DropColumn(targetTable, targetColumn), "drop column " + columnName + " from " + targetTable.FullName, key, skipped);
                return;
            }

            if (sourceColumn == null || targetColumn == null)
            {
                return;
            }

            if (sourceColumn.IsIdentity != targetColumn.IsIdentity)
            {
                AddManual("column " + columnName + ": identity cannot be added or removed with ALTER COLUMN; rebuild " + sourceTable.FullName + " by hand", key);
                return;
            }

            if (properties.Contains("Computed"))
            {
                AddManual("column " + columnName + ": computed expression changed; drop and re-add the column by hand", key);
                return;
            }

            if (properties.Contains("Type") || properties.Contains("Nullability") || properties.Contains("Collation"))
            {
                Add(
                    ExecutionPhase.AlterTables,
                    TableScriptBuilder.AlterColumn(sourceTable, sourceColumn),
                    "alter column " + columnName + " to " + sourceColumn.TypeDisplay,
                    key);
            }

            if (properties.Contains("Default"))
            {
                if (targetColumn.HasDefault)
                {
                    AddDrop(ExecutionPhase.AlterTables, TableScriptBuilder.DropDefault(targetTable, targetColumn), "drop default on " + columnName, key, skipped);
                }

                if (sourceColumn.HasDefault)
                {
                    Add(ExecutionPhase.AlterTables, TableScriptBuilder.AddDefault(sourceTable, sourceColumn), "add default on " + columnName, key);
                }
            }

            if (properties.Contains("Order"))
            {
                AddManual("column " + columnName + ": column order differs and SQL Server cannot reorder in place", key);
            }
        }

        private void AddIndexCreate(TableSchema table, IndexSchema index, ObjectKey key)
        {
            if (index.IsConstraintBacked)
            {
                Add(ExecutionPhase.CreateIndexesAndConstraints, TableScriptBuilder.AddConstraint(table, index), "add " + (index.IsPrimaryKey ? "primary key" : "unique constraint") + " " + index.Name + " on " + table.FullName, key);
            }
            else
            {
                Add(ExecutionPhase.CreateIndexesAndConstraints, TableScriptBuilder.CreateIndex(table, index), "create index " + index.Name + " on " + table.FullName, key);
            }
        }

        private void AddIndexDrop(TableSchema table, IndexSchema index, ObjectKey key, List<string> skipped)
        {
            if (index.IsConstraintBacked)
            {
                AddDrop(ExecutionPhase.DropIndexesAndConstraints, TableScriptBuilder.DropConstraint(table, index.Name), "drop constraint " + index.Name + " on " + table.FullName, key, skipped);
            }
            else
            {
                AddDrop(ExecutionPhase.DropIndexesAndConstraints, TableScriptBuilder.DropIndex(table, index), "drop index " + index.Name + " on " + table.FullName, key, skipped);
            }
        }

        // -------------------------------------------------- sequences, synonyms

        private void GenerateSequenceChanges(SchemaComparisonResult result, ObjectDifference difference, List<string> skipped)
        {
            ObjectKey key = difference.Key;
            SequenceSchema sourceItem = FindSequence(result.Source, key);
            SequenceSchema targetItem = FindSequence(result.Target, key);

            if (difference.Kind == DifferenceKind.SourceOnly && sourceItem != null)
            {
                Add(ExecutionPhase.CreateSequences, TableScriptBuilder.CreateSequence(sourceItem), "create sequence " + sourceItem.Schema + "." + sourceItem.Name, key);
            }
            else if (difference.Kind == DifferenceKind.TargetOnly && targetItem != null)
            {
                AddDrop(ExecutionPhase.DropSequencesAndSynonyms, TableScriptBuilder.DropSequence(targetItem), "drop sequence " + targetItem.Schema + "." + targetItem.Name, key, skipped);
            }
            else if (sourceItem != null)
            {
                Add(ExecutionPhase.CreateSequences, TableScriptBuilder.AlterSequence(sourceItem), "alter sequence " + sourceItem.Schema + "." + sourceItem.Name, key);
            }
        }

        private void GenerateSynonymChanges(SchemaComparisonResult result, ObjectDifference difference, List<string> skipped)
        {
            ObjectKey key = difference.Key;
            SynonymSchema sourceItem = FindSynonym(result.Source, key);
            SynonymSchema targetItem = FindSynonym(result.Target, key);

            if (difference.Kind == DifferenceKind.TargetOnly && targetItem != null)
            {
                AddDrop(ExecutionPhase.DropSequencesAndSynonyms, TableScriptBuilder.DropSynonym(targetItem), "drop synonym " + targetItem.Schema + "." + targetItem.Name, key, skipped);
                return;
            }

            if (targetItem != null && difference.Kind == DifferenceKind.Modified)
            {
                AddDrop(ExecutionPhase.DropSequencesAndSynonyms, TableScriptBuilder.DropSynonym(targetItem), "drop synonym " + targetItem.Schema + "." + targetItem.Name, key, skipped);
            }

            if (sourceItem != null)
            {
                Add(ExecutionPhase.CreateSynonyms, TableScriptBuilder.CreateSynonym(sourceItem), "create synonym " + sourceItem.Schema + "." + sourceItem.Name, key);
            }
        }

        // -------------------------------------------------------- programmable

        private void CollectProgrammableChanges(
            SchemaComparisonResult result,
            ObjectDifference difference,
            List<ProgrammableObjectSchema> creates,
            List<ProgrammableObjectSchema> drops)
        {
            ObjectKey key = difference.Key;
            ProgrammableObjectSchema sourceItem = result.Source.FindProgrammable(key.Schema, key.Name);
            ProgrammableObjectSchema targetItem = result.Target.FindProgrammable(key.Schema, key.Name);

            if (difference.Kind == DifferenceKind.TargetOnly && targetItem != null)
            {
                drops.Add(targetItem);
                return;
            }

            if (sourceItem == null)
            {
                return;
            }

            creates.Add(sourceItem);

            // Older servers have no CREATE OR ALTER, so a modified module has to be dropped first.
            if (!_options.UseCreateOrAlter && difference.Kind == DifferenceKind.Modified && targetItem != null)
            {
                drops.Add(targetItem);
            }
        }

        private string BuildCreateOrAlter(ProgrammableObjectSchema item)
        {
            if (string.IsNullOrWhiteSpace(item.Definition))
            {
                return "-- MANUAL: no definition text available for " + item.FullName;
            }

            string definition = item.Definition.TrimEnd();
            if (!_options.UseCreateOrAlter)
            {
                return definition;
            }

            return ModuleHeader.Replace(definition, "CREATE OR ALTER ", 1);
        }

        // ------------------------------------------------------------- helpers

        private ScriptStatement Add(
            ExecutionPhase phase,
            string sql,
            string description,
            ObjectKey? key,
            bool destructive = false,
            bool manual = false)
        {
            if (sql == null)
            {
                return null;
            }

            _counter++;
            var statement = new ScriptStatement
            {
                Order = ((int)phase * 100000) + _counter,
                Phase = phase,
                Sql = sql,
                Description = description,
                Object = key,
                IsDestructive = destructive,
                IsManual = manual
            };
            _statements.Add(statement);
            return statement;
        }

        private void AddDrop(ExecutionPhase phase, string sql, string description, ObjectKey? key, List<string> skipped)
        {
            if (sql == null)
            {
                return;
            }

            if (!_options.AllowDestructiveStatements)
            {
                skipped.Add(description);
                return;
            }

            Add(phase, sql, description, key, true);
        }

        private void AddManual(string note, ObjectKey? key)
        {
            Add(ExecutionPhase.AlterTables, "-- MANUAL: " + note, "manual: " + note, key, false, true);
        }

        private static SequenceSchema FindSequence(DatabaseSchema schema, ObjectKey key)
        {
            foreach (SequenceSchema item in schema.Sequences)
            {
                if (item.Key.Equals(key))
                {
                    return item;
                }
            }

            return null;
        }

        private static SynonymSchema FindSynonym(DatabaseSchema schema, ObjectKey key)
        {
            foreach (SynonymSchema item in schema.Synonyms)
            {
                if (item.Key.Equals(key))
                {
                    return item;
                }
            }

            return null;
        }
    }
}
