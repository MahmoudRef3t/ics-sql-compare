using System;
using System.Collections.Generic;
using System.Linq;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Sql
{
    /// <summary>
    /// Reads a whole database schema into the model. Every query goes through ISqlQueryProvider,
    /// so this class is tested with in-memory rows and never needs a server.
    /// </summary>
    public sealed class SqlServerSchemaReader
    {
        private readonly ISqlQueryProvider _provider;

        public SqlServerSchemaReader(ISqlQueryProvider provider)
        {
            if (provider == null)
            {
                throw new ArgumentNullException("provider");
            }

            _provider = provider;
        }

        public DatabaseSchema Read()
        {
            return Read(SchemaScope.All());
        }

        /// <summary>
        /// Reads only the object types the scope asks for: a comparison of tables alone never pays
        /// for the procedure bodies or the index metadata, and nothing out of scope can leak into
        /// the result because it was never read.
        /// </summary>
        public DatabaseSchema Read(SchemaScope scope)
        {
            return Read(scope, null);
        }

        /// <summary>
        /// Same read, but it tells the caller which phase it is starting. The phases are fixed and
        /// known before the first query runs, which is what makes a step-based progress honest.
        /// </summary>
        public DatabaseSchema Read(SchemaScope scope, Action<string> onPhase)
        {
            scope = scope ?? SchemaScope.All();
            var schema = new DatabaseSchema { CapturedAtUtc = DateTime.UtcNow };

            foreach (IDictionary<string, object> row in _provider.Query(SqlServerSchemaQueries.ServerInfo))
            {
                schema.ServerName = row.GetString("ServerName");
                schema.DatabaseName = row.GetString("DatabaseName");
                schema.ProductVersion = row.GetString("ProductVersion");
                break;
            }

            // Columns are the one thing a schema comparison cannot do without, so they are allowed
            // to fail loudly. Everything else is optional: an old server or a narrow login costs
            // that one object type, not the whole comparison.
            if (scope.NeedsTableStructure)
            {
                Report(onPhase, "tables");
                ReadColumns(schema);
                Report(onPhase, "indexes");
                TryRead(schema, SchemaObjectCategory.Indexes, ReadIndexes);
            }

            if (scope.Tables)
            {
                Report(onPhase, "keys");
                TryRead(schema, SchemaObjectCategory.Tables, ReadForeignKeys);
                TryRead(schema, SchemaObjectCategory.Tables, ReadCheckConstraints);
            }

            if (scope.NeedsProgrammableObjects)
            {
                Report(onPhase, "programmable");
                TryReadProgrammable(schema, scope);
            }

            if (scope.Sequences)
            {
                Report(onPhase, "sequences");
                TryRead(schema, SchemaObjectCategory.Sequences, ReadSequences);
            }

            if (scope.Synonyms)
            {
                Report(onPhase, "synonyms");
                TryRead(schema, SchemaObjectCategory.Synonyms, ReadSynonyms);
            }

            return schema;
        }

        private static void Report(Action<string> onPhase, string phase)
        {
            if (onPhase != null)
            {
                onPhase(phase);
            }
        }

        private void TryRead(DatabaseSchema schema, SchemaObjectCategory category, Action<DatabaseSchema> read)
        {
            try
            {
                read(schema);
            }
            catch (Exception exception)
            {
                schema.SkippedTypes.Add(new SkippedObjectType(category, OneLine(exception)));
            }
        }

        private void TryReadProgrammable(DatabaseSchema schema, SchemaScope scope)
        {
            try
            {
                ReadProgrammableObjects(schema, scope);
                ReadDependencies(schema);
            }
            catch (Exception exception)
            {
                // A failure here can be one kind or all of them; blame the kinds that were asked for.
                string reason = OneLine(exception);
                foreach (SchemaObjectCategory category in SchemaScope.Categories())
                {
                    if (category == SchemaObjectCategory.Views
                        || category == SchemaObjectCategory.Procedures
                        || category == SchemaObjectCategory.Functions)
                    {
                        if (scope[category])
                        {
                            schema.SkippedTypes.Add(new SkippedObjectType(category, reason));
                        }
                    }
                }
            }
        }

        private static string OneLine(Exception exception)
        {
            string message = (exception == null ? string.Empty : exception.Message) ?? string.Empty;
            message = message.Replace("\r", " ").Replace("\n", " ").Trim();
            while (message.Contains("  "))
            {
                message = message.Replace("  ", " ");
            }

            return message.Length > 200 ? message.Substring(0, 200) + "…" : message;
        }

        private void ReadColumns(DatabaseSchema schema)
        {
            foreach (IDictionary<string, object> row in _provider.Query(SqlServerSchemaQueries.Columns))
            {
                string schemaName = row.GetString("SchemaName");
                string tableName = row.GetString("TableName");
                TableSchema table = EnsureTable(schema, schemaName, tableName);
                table.Columns.Add(new ColumnSchema
                {
                    Name = row.GetString("ColumnName"),
                    Ordinal = row.GetInt32("ColumnId"),
                    TypeName = row.GetString("TypeName"),
                    MaxLength = row.GetInt32("MaxLength"),
                    Precision = row.GetInt32("Precision"),
                    Scale = row.GetInt32("Scale"),
                    IsNullable = row.GetBoolean("IsNullable"),
                    IsIdentity = row.GetBoolean("IsIdentity"),
                    IsComputed = row.GetBoolean("IsComputed"),
                    DefaultConstraintName = row.GetString("DefaultConstraintName"),
                    DefaultDefinition = row.GetString("DefaultDefinition"),
                    ComputedDefinition = row.GetString("ComputedDefinition"),
                    CollationName = row.GetString("CollationName")
                });
            }
        }

        private void ReadIndexes(DatabaseSchema schema)
        {
            foreach (IDictionary<string, object> row in _provider.Query(SqlServerSchemaQueries.Indexes))
            {
                TableSchema table = FindTable(schema, row.GetString("SchemaName"), row.GetString("TableName"));
                if (table == null)
                {
                    continue;
                }

                var index = new IndexSchema
                {
                    Name = row.GetString("IndexName"),
                    TypeDescription = row.GetString("TypeDescription"),
                    IsUnique = row.GetBoolean("IsUnique"),
                    IsPrimaryKey = row.GetBoolean("IsPrimaryKey"),
                    IsUniqueConstraint = row.GetBoolean("IsUniqueConstraint"),
                    HasFilter = row.GetBoolean("HasFilter"),
                    FilterDefinition = row.GetString("FilterDefinition")
                };

                foreach (string item in SplitList(row.GetString("KeyColumns")))
                {
                    bool descending = item.EndsWith(" DESC", StringComparison.OrdinalIgnoreCase);
                    string name = descending ? item.Substring(0, item.Length - 5) : item;
                    if (name.EndsWith(" ASC", StringComparison.OrdinalIgnoreCase))
                    {
                        name = name.Substring(0, name.Length - 4);
                    }

                    index.KeyColumns.Add(new IndexColumn(name.Trim(), descending));
                }

                foreach (string item in SplitList(row.GetString("IncludedColumns")))
                {
                    index.IncludedColumns.Add(item);
                }

                table.Indexes.Add(index);
            }
        }

        private void ReadForeignKeys(DatabaseSchema schema)
        {
            foreach (IDictionary<string, object> row in _provider.Query(SqlServerSchemaQueries.ForeignKeys))
            {
                TableSchema table = FindTable(schema, row.GetString("ParentSchema"), row.GetString("ParentTable"));
                if (table == null)
                {
                    continue;
                }

                var key = new ForeignKeySchema
                {
                    Name = row.GetString("ForeignKeyName"),
                    ParentSchema = row.GetString("ParentSchema"),
                    ParentTable = row.GetString("ParentTable"),
                    ReferencedSchema = row.GetString("ReferencedSchema"),
                    ReferencedTable = row.GetString("ReferencedTable"),
                    DeleteAction = row.GetString("DeleteAction"),
                    UpdateAction = row.GetString("UpdateAction"),
                    IsDisabled = row.GetBoolean("IsDisabled"),
                    IsNotTrusted = row.GetBoolean("IsNotTrusted")
                };

                List<string> parentColumns = SplitList(row.GetString("ParentColumns"));
                List<string> referencedColumns = SplitList(row.GetString("ReferencedColumns"));
                for (int position = 0; position < parentColumns.Count && position < referencedColumns.Count; position++)
                {
                    key.Columns.Add(new ForeignKeyColumnPair(parentColumns[position], referencedColumns[position]));
                }

                table.ForeignKeys.Add(key);
            }
        }

        private void ReadCheckConstraints(DatabaseSchema schema)
        {
            foreach (IDictionary<string, object> row in _provider.Query(SqlServerSchemaQueries.CheckConstraints))
            {
                TableSchema table = FindTable(schema, row.GetString("SchemaName"), row.GetString("TableName"));
                if (table == null)
                {
                    continue;
                }

                table.CheckConstraints.Add(new CheckConstraintSchema
                {
                    Name = row.GetString("ConstraintName"),
                    TableSchema = row.GetString("SchemaName"),
                    TableName = row.GetString("TableName"),
                    Definition = row.GetString("Definition"),
                    IsNotTrusted = row.GetBoolean("IsNotTrusted"),
                    IsDisabled = row.GetBoolean("IsDisabled")
                });
            }
        }

        private void ReadProgrammableObjects(DatabaseSchema schema, SchemaScope scope)
        {
            string query = SqlServerSchemaQueries.ProgrammableObjectsFor(scope);
            if (query == null)
            {
                return;
            }

            foreach (IDictionary<string, object> row in _provider.Query(query))
            {
                ObjectKind kind;
                if (!TryParseKind(row.GetString("ObjectType"), out kind))
                {
                    continue;
                }

                if (!scope.Includes(kind))
                {
                    continue;
                }

                schema.ProgrammableObjects.Add(new ProgrammableObjectSchema
                {
                    Schema = row.GetString("SchemaName"),
                    Name = row.GetString("ObjectName"),
                    Kind = kind,
                    Definition = row.GetString("Definition"),
                    ParentTable = row.GetString("ParentTable")
                });
            }
        }

        private void ReadDependencies(DatabaseSchema schema)
        {
            foreach (IDictionary<string, object> row in _provider.Query(SqlServerSchemaQueries.Dependencies))
            {
                ProgrammableObjectSchema owner = schema.FindProgrammable(row.GetString("SchemaName"), row.GetString("ObjectName"));
                if (owner == null)
                {
                    continue;
                }

                string referencedSchema = row.GetString("ReferencedSchema");
                string referencedName = row.GetString("ReferencedName");
                if (string.IsNullOrEmpty(referencedName))
                {
                    continue;
                }

                string fullName = string.IsNullOrEmpty(referencedSchema) ? referencedName : referencedSchema + "." + referencedName;
                if (!owner.Dependencies.Contains(fullName, StringComparer.OrdinalIgnoreCase))
                {
                    owner.Dependencies.Add(fullName);
                }
            }
        }

        private void ReadSequences(DatabaseSchema schema)
        {
            foreach (IDictionary<string, object> row in _provider.Query(SqlServerSchemaQueries.Sequences))
            {
                schema.Sequences.Add(new SequenceSchema
                {
                    Schema = row.GetString("SchemaName"),
                    Name = row.GetString("SequenceName"),
                    DataType = row.GetString("DataType"),
                    StartValue = row.GetInt64("StartValue"),
                    Increment = row.GetInt64("IncrementValue", 1)
                });
            }
        }

        private void ReadSynonyms(DatabaseSchema schema)
        {
            foreach (IDictionary<string, object> row in _provider.Query(SqlServerSchemaQueries.Synonyms))
            {
                schema.Synonyms.Add(new SynonymSchema
                {
                    Schema = row.GetString("SchemaName"),
                    Name = row.GetString("SynonymName"),
                    BaseObjectName = row.GetString("BaseObjectName")
                });
            }
        }

        private static TableSchema EnsureTable(DatabaseSchema schema, string schemaName, string tableName)
        {
            TableSchema table = FindTable(schema, schemaName, tableName);
            if (table != null)
            {
                return table;
            }

            table = new TableSchema { Schema = schemaName, Name = tableName };
            schema.Tables.Add(table);
            return table;
        }

        private static TableSchema FindTable(DatabaseSchema schema, string schemaName, string tableName)
        {
            return schema.FindTable(schemaName, tableName);
        }

        /// <summary>Splits "A ASC, B DESC" into its items, ignoring empty entries.</summary>
        private static List<string> SplitList(string text)
        {
            var items = new List<string>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return items;
            }

            foreach (string part in text.Split(','))
            {
                string trimmed = part.Trim();
                if (trimmed.Length > 0)
                {
                    items.Add(trimmed);
                }
            }

            return items;
        }

        public static bool TryParseKind(string objectType, out ObjectKind kind)
        {
            switch ((objectType ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "V":
                    kind = ObjectKind.View;
                    return true;
                case "P":
                    kind = ObjectKind.StoredProcedure;
                    return true;
                case "FN":
                    kind = ObjectKind.ScalarFunction;
                    return true;
                case "IF":
                    kind = ObjectKind.InlineTableFunction;
                    return true;
                case "TF":
                    kind = ObjectKind.TableValuedFunction;
                    return true;
                case "TR":
                    kind = ObjectKind.Trigger;
                    return true;
                default:
                    kind = ObjectKind.Table;
                    return false;
            }
        }
    }
}
