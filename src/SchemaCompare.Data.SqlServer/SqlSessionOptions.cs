using System;
using Microsoft.Data.SqlClient;

namespace SchemaCompare.Data.SqlServer
{
    /// <summary>
    /// The session options SQL Server demands when a database contains an indexed view, an index on a
    /// computed column, a filtered index, a query notification or an XML index. Without them a query
    /// against those objects is rejected with "SELECT failed because the following SET options have
    /// incorrect settings: 'ARITHABORT'". They are applied to every connection the app opens, so the
    /// result never depends on the login's own defaults.
    /// </summary>
    public static class SqlSessionOptions
    {
        public const string Script =
            "SET ARITHABORT ON;\n" +
            "SET ANSI_NULLS ON;\n" +
            "SET QUOTED_IDENTIFIER ON;\n" +
            "SET ANSI_PADDING ON;\n" +
            "SET ANSI_WARNINGS ON;\n" +
            "SET CONCAT_NULL_YIELDS_NULL ON;\n" +
            "SET NUMERIC_ROUNDABORT OFF;";

        /// <summary>Runs the SET statements on an already-open connection.</summary>
        public static void Apply(SqlConnection connection)
        {
            if (connection == null)
            {
                throw new ArgumentNullException("connection");
            }

            if (connection.State != System.Data.ConnectionState.Open)
            {
                throw new InvalidOperationException("The connection must be open before the session options are set.");
            }

            using (SqlCommand command = connection.CreateCommand())
            {
                command.CommandText = Script;
                command.CommandTimeout = 30;
                command.ExecuteNonQuery();
            }
        }
    }
}
