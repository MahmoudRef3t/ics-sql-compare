namespace SchemaCompare.Core.Sql
{
    /// <summary>What went wrong when a connection was tried, in terms a user can act on.</summary>
    public enum ConnectionFailureKind
    {
        None = 0,
        Network = 1,
        Login = 2,
        Database = 3,
        Timeout = 4,
        Encryption = 5,
        Unknown = 6
    }

    /// <summary>The outcome of a "Test connection" attempt.</summary>
    public sealed class ConnectionTestResult
    {
        private ConnectionTestResult(bool success, ConnectionFailureKind kind, string message)
        {
            Success = success;
            Kind = kind;
            Message = message;
        }

        public bool Success { get; }

        public ConnectionFailureKind Kind { get; }

        public string Message { get; }

        public static ConnectionTestResult Ok(string message)
        {
            return new ConnectionTestResult(true, ConnectionFailureKind.None, message);
        }

        public static ConnectionTestResult Fail(ConnectionFailureKind kind, string message)
        {
            return new ConnectionTestResult(false, kind, message);
        }

        public override string ToString()
        {
            return (Success ? "OK: " : "Failed: ") + Message;
        }
    }
}
