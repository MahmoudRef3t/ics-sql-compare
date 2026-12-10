using System;
using Microsoft.Data.SqlClient;
using SchemaCompare.Core.Sql;

namespace SchemaCompare.Data.SqlServer
{
    /// <summary>
    /// Takes a full backup before a script is applied. The path is on the SQL Server machine, not on
    /// this one, which is the mistake that makes BACKUP fail with "access denied".
    /// </summary>
    public static class SqlServerBackup
    {
        public static ConnectionTestResult Backup(string connectionString, string backupFolderOnServer, string label = null)
        {
            if (string.IsNullOrWhiteSpace(backupFolderOnServer))
            {
                return ConnectionTestResult.Fail(ConnectionFailureKind.Unknown, "A backup folder on the SQL Server machine is required.");
            }

            try
            {
                var builder = new SqlConnectionStringBuilder(connectionString);
                string database = builder.InitialCatalog;
                if (string.IsNullOrEmpty(database))
                {
                    return ConnectionTestResult.Fail(ConnectionFailureKind.Database, "The target connection has no database name, so there is nothing to back up.");
                }

                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string name = (string.IsNullOrEmpty(label) ? database : label) + "-" + stamp + ".bak";
                string path = backupFolderOnServer.TrimEnd('\\', '/') + "\\" + name;

                string sql = "BACKUP DATABASE " + Quote(database) + " TO DISK = @path WITH INIT, COPY_ONLY, CHECKSUM, STATS = 10;";
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    SqlSessionOptions.Apply(connection);
                    using (SqlCommand command = connection.CreateCommand())
                    {
                        command.CommandTimeout = 0;
                        command.CommandText = sql;
                        command.Parameters.AddWithValue("@path", path);
                        command.ExecuteNonQuery();
                    }
                }

                return ConnectionTestResult.Ok(path);
            }
            catch (Exception exception)
            {
                ConnectionTestResult diagnosed = SqlConnectionDiagnostics.Diagnose(exception);
                return ConnectionTestResult.Fail(diagnosed.Kind, diagnosed.Message);
            }
        }

        private static string Quote(string name)
        {
            return "[" + name.Replace("]", "]]") + "]";
        }
    }
}
