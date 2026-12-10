using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using SchemaCompare.Core.Sql;

namespace SchemaCompare.Data.SqlServer
{
    /// <summary>
    /// The only class that actually talks to SQL Server. It keeps one connection per provider and
    /// returns rows as plain dictionaries so the core library stays free of ADO.NET types.
    /// </summary>
    public sealed class SqlConnectionQueryProvider : ISqlQueryProvider, IDisposable
    {
        private readonly string _connectionString;
        private readonly int _commandTimeoutSeconds;
        private SqlConnection _connection;
        private bool _disposed;

        public SqlConnectionQueryProvider(string connectionString, int commandTimeoutSeconds = 120)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("A connection string is required.", "connectionString");
            }

            _connectionString = connectionString;
            _commandTimeoutSeconds = commandTimeoutSeconds;
        }

        /// <summary>Builds a connection string for the login dialog.</summary>
        public static string BuildConnectionString(
            string server,
            string database,
            bool integratedSecurity,
            string userName = null,
            string password = null,
            bool trustServerCertificate = true)
        {
            var builder = new SqlConnectionStringBuilder
            {
                DataSource = server,
                InitialCatalog = database,
                IntegratedSecurity = integratedSecurity,
                TrustServerCertificate = trustServerCertificate,
                ApplicationName = "ICS SQL COMPARE",
                ConnectTimeout = 15
            };

            if (!integratedSecurity)
            {
                builder.UserID = userName ?? string.Empty;
                if (!string.IsNullOrEmpty(password))
                {
                    builder.Password = password;
                }
            }

            return builder.ConnectionString;
        }

        public IReadOnlyList<IDictionary<string, object>> Query(string sql)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException("SqlConnectionQueryProvider");
            }

            SqlConnection connection = GetConnection();
            using (SqlCommand command = connection.CreateCommand())
            {
                command.CommandText = sql;
                command.CommandType = CommandType.Text;
                command.CommandTimeout = _commandTimeoutSeconds;

                var rows = new List<IDictionary<string, object>>();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var row = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                        for (int index = 0; index < reader.FieldCount; index++)
                        {
                            row[reader.GetName(index)] = reader.IsDBNull(index) ? null : reader.GetValue(index);
                        }

                        rows.Add(row);
                    }
                }

                return rows;
            }
        }

        private SqlConnection GetConnection()
        {
            if (_connection == null)
            {
                _connection = new SqlConnection(_connectionString);
            }

            if (_connection.State != ConnectionState.Open)
            {
                _connection.Open();

                // A database with an indexed view or an index on a computed column rejects every query
                // unless the session carries the options SQL Server asks for.
                SqlSessionOptions.Apply(_connection);
            }

            return _connection;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_connection != null)
            {
                _connection.Dispose();
                _connection = null;
            }
        }
    }
}
