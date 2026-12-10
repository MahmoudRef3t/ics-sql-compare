using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.SqlClient;

namespace SchemaCompare.IntegrationTests
{
    /// <summary>Small helpers for driving a real SQL Server from the integration tests.</summary>
    internal static class SqlTestServer
    {
        public static string ConnectionString
        {
            get { return Environment.GetEnvironmentVariable(RealSqlServerFactAttribute.EnvironmentVariable); }
        }

        /// <summary>The configured connection string, pointed at a specific database.</summary>
        public static string ForDatabase(string database)
        {
            var builder = new SqlConnectionStringBuilder(ConnectionString)
            {
                InitialCatalog = database,
                TrustServerCertificate = true,
                ConnectTimeout = 30
            };
            return builder.ConnectionString;
        }

        public static void Execute(string database, string sql)
        {
            using (var connection = new SqlConnection(ForDatabase(database)))
            {
                connection.Open();
                foreach (string batch in SplitBatches(sql))
                {
                    if (string.IsNullOrWhiteSpace(batch))
                    {
                        continue;
                    }

                    using (SqlCommand command = connection.CreateCommand())
                    {
                        command.CommandTimeout = 120;
                        command.CommandText = batch;
                        command.ExecuteNonQuery();
                    }
                }
            }
        }

        public static object Scalar(string database, string sql)
        {
            using (var connection = new SqlConnection(ForDatabase(database)))
            {
                connection.Open();
                using (SqlCommand command = connection.CreateCommand())
                {
                    command.CommandTimeout = 120;
                    command.CommandText = sql;
                    return command.ExecuteScalar();
                }
            }
        }

        public static void DropDatabase(string database)
        {
            Execute("master", "IF DB_ID('" + database + "') IS NOT NULL BEGIN ALTER DATABASE [" + database
                + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + database + "]; END");
        }

        public static void CreateDatabase(string database)
        {
            Execute("master", "IF DB_ID('" + database + "') IS NULL CREATE DATABASE [" + database + "];");
        }

        /// <summary>Splits a generated script on its GO separators, the same way SSMS does.</summary>
        public static List<string> SplitBatches(string script)
        {
            var batches = new List<string>();
            using (var reader = new StringReader(script ?? string.Empty))
            {
                var current = new System.Text.StringBuilder();
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.Equals(line.Trim(), "GO", StringComparison.OrdinalIgnoreCase))
                    {
                        batches.Add(current.ToString());
                        current.Clear();
                        continue;
                    }

                    current.AppendLine(line);
                }

                if (current.Length > 0)
                {
                    batches.Add(current.ToString());
                }
            }

            return batches;
        }
    }
}
