using System;
using Microsoft.Data.SqlClient;
using SchemaCompare.Core.Script;

namespace SchemaCompare.Data.SqlServer
{
    /// <summary>
    /// Runs the generated statements against the target inside one transaction. Every statement goes
    /// through the same connection and transaction, so a failure half way leaves the database exactly
    /// as it was before the run.
    /// </summary>
    public sealed class SqlScriptExecutor : IScriptExecutor, IDisposable
    {
        private readonly string _connectionString;
        private readonly int _commandTimeoutSeconds;
        private SqlConnection _connection;
        private SqlTransaction _transaction;

        public SqlScriptExecutor(string connectionString, int commandTimeoutSeconds = 0)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("A connection string is required.", "connectionString");
            }

            _connectionString = connectionString;
            _commandTimeoutSeconds = commandTimeoutSeconds;
        }

        public string DatabaseName { get; private set; }

        public void Begin()
        {
            _connection = new SqlConnection(_connectionString);
            _connection.Open();
            SqlSessionOptions.Apply(_connection);
            DatabaseName = _connection.Database;
            _transaction = _connection.BeginTransaction();
        }

        public void Execute(string sql)
        {
            if (_connection == null || _transaction == null)
            {
                throw new InvalidOperationException("Begin() must be called before Execute().");
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                return;
            }

            using (SqlCommand command = _connection.CreateCommand())
            {
                command.Transaction = _transaction;
                command.CommandText = sql;
                command.CommandTimeout = _commandTimeoutSeconds > 0 ? _commandTimeoutSeconds : 120;
                command.ExecuteNonQuery();
            }
        }

        public void Commit()
        {
            if (_transaction != null)
            {
                _transaction.Commit();
                _transaction.Dispose();
                _transaction = null;
            }
        }

        public void Rollback()
        {
            if (_transaction != null)
            {
                try
                {
                    _transaction.Rollback();
                }
                finally
                {
                    _transaction.Dispose();
                    _transaction = null;
                }
            }
        }

        public void End()
        {
            if (_transaction != null)
            {
                _transaction.Dispose();
                _transaction = null;
            }

            if (_connection != null)
            {
                _connection.Dispose();
                _connection = null;
            }
        }

        public void Dispose()
        {
            End();
        }
    }
}
