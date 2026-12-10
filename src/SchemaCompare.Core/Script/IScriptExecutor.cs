using System;

namespace SchemaCompare.Core.Script
{
    /// <summary>
    /// Runs the generated statements somewhere. The core library never touches a real connection
    /// itself: the SQL Server implementation lives in SchemaCompare.Data.SqlServer and the tests use
    /// an in-memory recorder.
    /// </summary>
    public interface IScriptExecutor
    {
        /// <summary>Opens the connection and starts the transaction every statement joins.</summary>
        void Begin();

        /// <summary>Runs one statement. Throws on failure so the applier can roll back.</summary>
        void Execute(string sql);

        void Commit();

        void Rollback();

        /// <summary>Closes the connection; always called, whatever happened.</summary>
        void End();
    }
}
