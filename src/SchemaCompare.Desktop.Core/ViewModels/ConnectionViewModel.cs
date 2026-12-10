using Microsoft.Data.SqlClient;
using SchemaCompare.Data.SqlServer;
using SchemaCompare.Desktop.Mvvm;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>One side of the comparison: server, database and how to log in.</summary>
    public sealed class ConnectionViewModel : ObservableObject
    {
        private string _server = string.Empty;
        private string _database = string.Empty;
        private bool _integratedSecurity = true;
        private string _userName = string.Empty;
        private string _password = string.Empty;

        public string Server
        {
            get { return _server; }
            set
            {
                if (SetProperty(ref _server, value))
                {
                    OnPropertyChanged("DisplayName");
                    OnPropertyChanged("IsConfigured");
                }
            }
        }

        public string Database
        {
            get { return _database; }
            set
            {
                if (SetProperty(ref _database, value))
                {
                    OnPropertyChanged("DisplayName");
                    OnPropertyChanged("IsConfigured");
                }
            }
        }

        public bool IntegratedSecurity
        {
            get { return _integratedSecurity; }
            set { SetProperty(ref _integratedSecurity, value); }
        }

        public string UserName
        {
            get { return _userName; }
            set { SetProperty(ref _userName, value); }
        }

        public string Password
        {
            get { return _password; }
            set { SetProperty(ref _password, value); }
        }

        public string DisplayName
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Server))
                {
                    return "(not set)";
                }

                return string.IsNullOrWhiteSpace(Database) ? Server : Server + " / " + Database;
            }
        }

        public bool IsConfigured
        {
            get { return !string.IsNullOrWhiteSpace(Server) && !string.IsNullOrWhiteSpace(Database); }
        }

        public string BuildConnectionString()
        {
            return SqlConnectionQueryProvider.BuildConnectionString(
                Server,
                Database,
                IntegratedSecurity,
                UserName,
                Password);
        }

        /// <summary>The password is never written to disk; it is typed again after a restart.</summary>
        public string BuildPersistedConnectionString()
        {
            return SqlConnectionQueryProvider.BuildConnectionString(
                Server,
                Database,
                IntegratedSecurity,
                UserName,
                null);
        }

        public void LoadFrom(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return;
            }

            try
            {
                var builder = new SqlConnectionStringBuilder(connectionString);
                Server = builder.DataSource;
                Database = builder.InitialCatalog;
                IntegratedSecurity = builder.IntegratedSecurity;
                UserName = builder.UserID;
            }
            catch (System.ArgumentException)
            {
                // A hand-edited or corrupted entry just leaves the fields empty.
            }
        }
    }
}
