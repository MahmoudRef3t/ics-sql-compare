using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using SchemaCompare.Core.Sql;

namespace SchemaCompare.Data.SqlServer
{
    /// <summary>
    /// Turns the raw exception SQL Server hands back into something a user can act on:
    /// which field is wrong (server, login, database) and what to do about it.
    /// </summary>
    public static class SqlConnectionDiagnostics
    {
        /// <summary>Maps an exception to a failure kind and a readable sentence.</summary>
        public static ConnectionTestResult Diagnose(Exception exception)
        {
            if (exception == null)
            {
                return ConnectionTestResult.Fail(ConnectionFailureKind.Unknown, "Unknown error.");
            }

            var sqlException = exception as SqlException;
            if (sqlException == null)
            {
                if (exception is InvalidOperationException)
                {
                    return ConnectionTestResult.Fail(
                        ConnectionFailureKind.Network,
                        "The connection string could not be used: " + exception.Message);
                }

                if (exception is ArgumentException)
                {
                    return ConnectionTestResult.Fail(
                        ConnectionFailureKind.Unknown,
                        "The connection settings are not valid: " + exception.Message);
                }

                if (exception is TimeoutException)
                {
                    return ConnectionTestResult.Fail(
                        ConnectionFailureKind.Timeout,
                        "The server did not answer in time. Check the server name, the network and the firewall.");
                }

                return ConnectionTestResult.Fail(ConnectionFailureKind.Unknown, exception.Message);
            }

            foreach (SqlError error in sqlException.Errors)
            {
                ConnectionTestResult mapped = MapNumber(error.Number, error.Message);
                if (mapped != null)
                {
                    return mapped;
                }
            }

            return ConnectionTestResult.Fail(ConnectionFailureKind.Unknown, sqlException.Message);
        }

        private static ConnectionTestResult MapNumber(int number, string message)
        {
            switch (number)
            {
                case 18456:
                case 18452:
                    return ConnectionTestResult.Fail(
                        ConnectionFailureKind.Login,
                        "The login was rejected. Check the user name and password. If the account uses Windows "
                        + "authentication, choose \"Windows authentication\". If it is a SQL login, make sure the "
                        + "server allows SQL Server authentication (Mixed Mode).");

                case 4060:
                    return ConnectionTestResult.Fail(
                        ConnectionFailureKind.Database,
                        "The server was reached but the database could not be opened. Either the name is wrong or "
                        + "this login has no access to it.");

                case 40615:
                case 40613:
                    return ConnectionTestResult.Fail(
                        ConnectionFailureKind.Network,
                        "The server refused the connection at the firewall level. Add this machine's IP address to "
                        + "the server's firewall rules.");

                case 53:
                case 2:
                case 26:
                case 40:
                case 11001:
                    return ConnectionTestResult.Fail(
                        ConnectionFailureKind.Network,
                        "The server \"" + message + "\" was not found. Check the server name, the instance name and "
                        + "that the SQL Server service is running.");

                case -2:
                    return ConnectionTestResult.Fail(
                        ConnectionFailureKind.Timeout,
                        "The connection timed out. The server may be unreachable, the port may be blocked, or the "
                        + "server may be too busy to answer.");

                case 233:
                case 64:
                case 10054:
                case 10060:
                    return ConnectionTestResult.Fail(
                        ConnectionFailureKind.Network,
                        "The connection was closed by the server. Check the network, VPN and firewall between this "
                        + "machine and the server.");

                case 47073:
                case 20:
                    return ConnectionTestResult.Fail(
                        ConnectionFailureKind.Encryption,
                        "The server's certificate could not be trusted. Either use a trusted certificate or turn on "
                        + "\"Trust server certificate\" for this connection.");

                case 18470:
                    return ConnectionTestResult.Fail(
                        ConnectionFailureKind.Login,
                        "The login exists but is disabled or locked out. Ask the database administrator to enable it.");

                default:
                    return null;
            }
        }

        /// <summary>
        /// The databases this login can open, read from the server so the picker never shows a name
        /// that does not exist. Returns an empty list and sets <paramref name="error"/> on failure.
        /// </summary>
        public static List<string> ListDatabases(string connectionString, out string error)
        {
            error = null;
            var names = new List<string>();
            try
            {
                var builder = new SqlConnectionStringBuilder(connectionString)
                {
                    InitialCatalog = "master",
                    ConnectTimeout = 15
                };

                using (var provider = new SqlConnectionQueryProvider(builder.ConnectionString, 30))
                {
                    names = new SqlServerDatabaseLister(provider).List();
                }
            }
            catch (Exception exception)
            {
                error = Diagnose(exception).Message;
            }

            return names;
        }
    }
}
