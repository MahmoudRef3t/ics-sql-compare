using System;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Demo
{
    /// <summary>
    /// Two hand-built schemas that mirror the CityLand case (widened column, new column, changed
    /// default, index swapped, view body changed). Used by the CLI demo and by the desktop app's
    /// first-run screen so the window shows real differences before a server is configured.
    /// </summary>
    public static class DemoSchemas
    {
        public static DatabaseSchema Source()
        {
            var schema = new DatabaseSchema
            {
                ServerName = "SRV-SQL01",
                DatabaseName = "CityLand_Prod",
                ProductVersion = "15.0.2000.5",
                CapturedAtUtc = DateTime.UtcNow
            };

            TableSchema dist = Table("dbo", "CL_DIST");
            dist.Columns.Add(Column("CUST_NO", "int", 4, false, 1, true));
            dist.Columns.Add(Column("CUST_NAME", "nvarchar", 300, false, 2));
            dist.Columns.Add(Column("PHONE", "varchar", 20, true, 3));
            dist.Columns.Add(Column("BALANCE", "decimal", 9, false, 4, false, 18, 2));
            dist.Columns.Add(Column("CREATED_AT", "datetime", 8, false, 5, false, 0, 0, "(getdate())"));
            dist.Indexes.Add(PrimaryKey("PK_CL_DIST", "CUST_NO"));
            dist.Indexes.Add(Index("IX_CL_DIST_NAME", "CUST_NAME"));
            schema.Tables.Add(dist);

            TableSchema city = Table("dbo", "CL_CITY");
            city.Columns.Add(Column("CITY_NO", "int", 4, false, 1, true));
            city.Columns.Add(Column("CITY_NAME", "nvarchar", 100, false, 2));
            city.Indexes.Add(PrimaryKey("PK_CL_CITY", "CITY_NO"));
            schema.Tables.Add(city);

            ProgrammableObjectSchema view = Module(ObjectKind.View, "vw_CustomerBalance",
                "CREATE VIEW dbo.vw_CustomerBalance AS\r\nSELECT CUST_NO, CUST_NAME, BALANCE\r\nFROM dbo.CL_DIST\r\nWHERE BALANCE <> 0");
            view.Dependencies.Add("dbo.CL_DIST");
            schema.ProgrammableObjects.Add(view);

            return schema;
        }

        public static DatabaseSchema Target()
        {
            var schema = new DatabaseSchema
            {
                ServerName = "SRV-SQL01",
                DatabaseName = "CityLand_Test",
                ProductVersion = "15.0.2000.5",
                CapturedAtUtc = DateTime.UtcNow
            };

            TableSchema dist = Table("dbo", "CL_DIST");
            dist.Columns.Add(Column("CUST_NO", "int", 4, false, 1, true));
            dist.Columns.Add(Column("CUST_NAME", "nvarchar", 200, false, 2));
            dist.Columns.Add(Column("BALANCE", "decimal", 9, false, 3, false, 12, 2));
            dist.Columns.Add(Column("CREATED_AT", "datetime", 8, false, 4, false, 0, 0, "(sysdatetime())"));
            dist.Indexes.Add(PrimaryKey("PK_CL_DIST", "CUST_NO"));
            dist.Indexes.Add(Index("IX_CL_DIST_OLD", "CUST_NO"));
            schema.Tables.Add(dist);

            TableSchema city = Table("dbo", "CL_CITY");
            city.Columns.Add(Column("CITY_NO", "int", 4, false, 1, true));
            city.Columns.Add(Column("CITY_NAME", "nvarchar", 100, false, 2));
            city.Indexes.Add(PrimaryKey("PK_CL_CITY", "CITY_NO"));
            schema.Tables.Add(city);

            ProgrammableObjectSchema view = Module(ObjectKind.View, "vw_CustomerBalance",
                "SET ANSI_NULLS ON\r\nGO\r\nCREATE VIEW dbo.vw_CustomerBalance AS\r\nSELECT CUST_NO, CUST_NAME, BALANCE\r\nFROM dbo.CL_DIST\r\nWHERE BALANCE > 0");
            view.Dependencies.Add("dbo.CL_DIST");
            schema.ProgrammableObjects.Add(view);

            return schema;
        }

        private static TableSchema Table(string schema, string name)
        {
            return new TableSchema { Schema = schema, Name = name };
        }

        private static ProgrammableObjectSchema Module(ObjectKind kind, string name, string definition)
        {
            return new ProgrammableObjectSchema { Schema = "dbo", Name = name, Kind = kind, Definition = definition };
        }

        private static ColumnSchema Column(
            string name,
            string type,
            int maxLength,
            bool nullable,
            int ordinal,
            bool identity = false,
            int precision = 0,
            int scale = 0,
            string defaultValue = null)
        {
            return new ColumnSchema
            {
                Name = name,
                TypeName = type,
                MaxLength = maxLength,
                Precision = precision,
                Scale = scale,
                IsNullable = nullable,
                Ordinal = ordinal,
                IsIdentity = identity,
                DefaultDefinition = defaultValue,
                DefaultConstraintName = defaultValue == null ? null : "DF_CL_DIST_" + name
            };
        }

        private static IndexSchema Index(string name, params string[] columns)
        {
            var index = new IndexSchema { Name = name, TypeDescription = "NONCLUSTERED" };
            foreach (string column in columns)
            {
                index.KeyColumns.Add(new IndexColumn(column, false));
            }

            return index;
        }

        private static IndexSchema PrimaryKey(string name, params string[] columns)
        {
            IndexSchema index = Index(name, columns);
            index.IsPrimaryKey = true;
            index.IsUnique = true;
            index.TypeDescription = "CLUSTERED";
            return index;
        }
    }
}
