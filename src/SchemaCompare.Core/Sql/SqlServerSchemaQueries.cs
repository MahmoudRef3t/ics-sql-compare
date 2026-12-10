using System.Collections.Generic;
using System.Globalization;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Sql
{
    /// <summary>
    /// Catalog queries. They stick to views that exist since SQL Server 2008 and avoid
    /// STRING_AGG (2017+) so the same build reads old and new servers.
    /// </summary>
    public static class SqlServerSchemaQueries
    {
        /// <summary>Databases the current login can open; used by the database picker in the connect dialog.</summary>
    public const string Databases = @"
SELECT [name]
FROM sys.databases
WHERE [state] = 0
  AND HAS_DBACCESS([name]) = 1
ORDER BY [name];";

    public const string ServerInfo = @"
SELECT @@SERVERNAME AS ServerName,
       DB_NAME() AS DatabaseName,
       CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(64)) AS ProductVersion,
       CAST(SERVERPROPERTY('ProductLevel') AS nvarchar(64)) AS ProductLevel;";

        public const string Columns = @"
SELECT s.name AS SchemaName, t.name AS TableName, c.column_id AS ColumnId, c.name AS ColumnName,
       ty.name AS TypeName, c.max_length AS MaxLength, c.precision AS Precision, c.scale AS Scale,
       c.is_nullable AS IsNullable, c.is_identity AS IsIdentity, c.is_computed AS IsComputed,
       dc.name AS DefaultConstraintName, dc.definition AS DefaultDefinition,
       cc.definition AS ComputedDefinition, c.collation_name AS CollationName
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id = t.schema_id
JOIN sys.columns c ON c.object_id = t.object_id
JOIN sys.types ty ON ty.user_type_id = c.user_type_id
LEFT JOIN sys.default_constraints dc ON dc.object_id = c.default_object_id
LEFT JOIN sys.computed_columns cc ON cc.object_id = c.object_id AND cc.column_id = c.column_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name, c.column_id;";

        public const string Indexes = @"
SELECT s.name AS SchemaName, t.name AS TableName, i.name AS IndexName, i.type_desc AS TypeDescription,
       i.is_unique AS IsUnique, i.is_primary_key AS IsPrimaryKey, i.is_unique_constraint AS IsUniqueConstraint,
       i.has_filter AS HasFilter, i.filter_definition AS FilterDefinition,
       STUFF((SELECT ', ' + c2.name + CASE WHEN ic2.is_descending_key = 1 THEN ' DESC' ELSE ' ASC' END
              FROM sys.index_columns ic2
              JOIN sys.columns c2 ON c2.object_id = ic2.object_id AND c2.column_id = ic2.column_id
              WHERE ic2.object_id = i.object_id AND ic2.index_id = i.index_id AND ic2.is_included_column = 0
              ORDER BY ic2.key_ordinal
              FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, '') AS KeyColumns,
       STUFF((SELECT ', ' + c3.name
              FROM sys.index_columns ic3
              JOIN sys.columns c3 ON c3.object_id = ic3.object_id AND c3.column_id = ic3.column_id
              WHERE ic3.object_id = i.object_id AND ic3.index_id = i.index_id AND ic3.is_included_column = 1
              ORDER BY ic3.index_column_id
              FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, '') AS IncludedColumns
FROM sys.indexes i
JOIN sys.tables t ON t.object_id = i.object_id
JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE t.is_ms_shipped = 0 AND i.index_id > 0 AND i.is_hypothetical = 0 AND i.name IS NOT NULL
ORDER BY s.name, t.name, i.name;";

        public const string ForeignKeys = @"
SELECT fk.name AS ForeignKeyName, ps.name AS ParentSchema, pt.name AS ParentTable,
       rs.name AS ReferencedSchema, rt.name AS ReferencedTable,
       fk.delete_referential_action_desc AS DeleteAction, fk.update_referential_action_desc AS UpdateAction,
       fk.is_disabled AS IsDisabled, fk.is_not_trusted AS IsNotTrusted,
       STUFF((SELECT ', ' + pc.name
              FROM sys.foreign_key_columns fkc
              JOIN sys.columns pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
              WHERE fkc.constraint_object_id = fk.object_id
              ORDER BY fkc.constraint_column_id
              FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, '') AS ParentColumns,
       STUFF((SELECT ', ' + rc.name
              FROM sys.foreign_key_columns fkc
              JOIN sys.columns rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
              WHERE fkc.constraint_object_id = fk.object_id
              ORDER BY fkc.constraint_column_id
              FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, '') AS ReferencedColumns
FROM sys.foreign_keys fk
JOIN sys.tables pt ON pt.object_id = fk.parent_object_id
JOIN sys.schemas ps ON ps.schema_id = pt.schema_id
JOIN sys.tables rt ON rt.object_id = fk.referenced_object_id
JOIN sys.schemas rs ON rs.schema_id = rt.schema_id
WHERE pt.is_ms_shipped = 0
ORDER BY ps.name, pt.name, fk.name;";

        public const string CheckConstraints = @"
SELECT cc.name AS ConstraintName, s.name AS SchemaName, t.name AS TableName,
       cc.definition AS Definition, cc.is_not_trusted AS IsNotTrusted, cc.is_disabled AS IsDisabled
FROM sys.check_constraints cc
JOIN sys.tables t ON t.object_id = cc.parent_object_id
JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name, cc.name;";

        public const string ProgrammableObjects = @"
SELECT s.name AS SchemaName, o.name AS ObjectName, RTRIM(o.type) AS ObjectType, m.definition AS Definition,
       CASE WHEN o.parent_object_id <> 0
            THEN OBJECT_SCHEMA_NAME(o.parent_object_id) + '.' + OBJECT_NAME(o.parent_object_id)
       END AS ParentTable
FROM sys.objects o
JOIN sys.schemas s ON s.schema_id = o.schema_id
LEFT JOIN sys.sql_modules m ON m.object_id = o.object_id
WHERE o.is_ms_shipped = 0 AND o.type IN ({0})
ORDER BY s.name, o.name;";

        /// <summary>
        /// The programmable-object query narrowed to the types in scope, so an unticked type is not
        /// even sent over the wire. Null when no programmable type is in scope at all.
        /// </summary>
        public static string ProgrammableObjectsFor(SchemaScope scope)
        {
            scope = scope ?? SchemaScope.All();
            var codes = new List<string>();
            if (scope.Tables)
            {
                codes.Add("'TR'"); // triggers belong to tables
            }

            if (scope.Views)
            {
                codes.Add("'V'");
            }

            if (scope.Procedures)
            {
                codes.Add("'P'");
            }

            if (scope.Functions)
            {
                codes.Add("'FN'");
                codes.Add("'IF'");
                codes.Add("'TF'");
            }

            if (codes.Count == 0)
            {
                return null;
            }

            return string.Format(CultureInfo.InvariantCulture, ProgrammableObjects, string.Join(", ", codes));
        }

        public const string Dependencies = @"
SELECT OBJECT_SCHEMA_NAME(d.referencing_id) AS SchemaName,
       OBJECT_NAME(d.referencing_id) AS ObjectName,
       OBJECT_SCHEMA_NAME(d.referenced_id) AS ReferencedSchema,
       OBJECT_NAME(d.referenced_id) AS ReferencedName
FROM sys.sql_expression_dependencies d
WHERE d.referencing_id IS NOT NULL
  AND d.referenced_id IS NOT NULL
  AND OBJECTPROPERTY(d.referencing_id, 'IsMSShipped') = 0;";

        public const string Sequences = @"
SELECT s.name AS SchemaName, sq.name AS SequenceName, TYPE_NAME(sq.user_type_id) AS DataType,
       CAST(sq.start_value AS bigint) AS StartValue, CAST(sq.increment AS bigint) AS IncrementValue
FROM sys.sequences sq
JOIN sys.schemas s ON s.schema_id = sq.schema_id
ORDER BY s.name, sq.name;";

        public const string Synonyms = @"
SELECT s.name AS SchemaName, sy.name AS SynonymName, sy.base_object_name AS BaseObjectName
FROM sys.synonyms sy
JOIN sys.schemas s ON s.schema_id = sy.schema_id
ORDER BY s.name, sy.name;";
    }
}
