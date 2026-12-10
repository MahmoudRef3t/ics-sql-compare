using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using SchemaCompare.Core.Sql;
using SchemaCompare.Data.SqlServer;
using SchemaCompare.Desktop.Mvvm;
using SchemaCompare.Desktop.Security;
using SchemaCompare.Desktop.Settings;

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
        private string _testMessage = string.Empty;
        private bool _testFailed;
        private bool _isTesting;
        private bool _rememberPassword = true;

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
                    OnPropertyChanged("DatabaseCaption");
                    OnPropertyChanged("IsConfigured");
                }
            }
        }

        /// <summary>What the database picker shows: the name, or a plain invitation.</summary>
        public string DatabaseCaption
        {
            get { return string.IsNullOrWhiteSpace(_database) ? "(pick a database)" : _database; }
        }

        public bool IntegratedSecurity
        {
            get { return _integratedSecurity; }
            set
            {
                if (SetProperty(ref _integratedSecurity, value))
                {
                    OnPropertyChanged("UsesSqlAuthentication");
                }
            }
        }

        /// <summary>Inverse of <see cref="IntegratedSecurity"/>, so the XAML can bind a plain visibility.</summary>
        public bool UsesSqlAuthentication
        {
            get { return !_integratedSecurity; }
            set { IntegratedSecurity = !value; }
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

        /// <summary>The user's choice to keep this password in settings, protected by DPAPI.</summary>
        public bool RememberPassword
        {
            get { return _rememberPassword; }
            set { SetProperty(ref _rememberPassword, value); }
        }

        public string TestMessage
        {
            get { return _testMessage; }
            private set
            {
                if (SetProperty(ref _testMessage, value))
                {
                    OnPropertyChanged("HasTestMessage");
                }
            }
        }

        public bool HasTestMessage
        {
            get { return !string.IsNullOrEmpty(_testMessage); }
        }

        public bool TestFailed
        {
            get { return _testFailed; }
            private set { SetProperty(ref _testFailed, value); }
        }

        public bool IsTesting
        {
            get { return _isTesting; }
            private set { SetProperty(ref _isTesting, value); }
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

        /// <summary>The same settings with no password, used when nothing may be stored.</summary>
        public string BuildPersistedConnectionString()
        {
            return SqlConnectionQueryProvider.BuildConnectionString(
                Server,
                Database,
                IntegratedSecurity,
                UserName,
                null);
        }

        /// <summary>Runs the "Test" button and leaves a message the user can act on.</summary>
        public ConnectionTestResult Test()
        {
            IsTesting = true;
            TestMessage = "Testing…";
            TestFailed = false;
            try
            {
                ConnectionTestResult result = SqlServerConnection.Test(
                    Server,
                    Database,
                    IntegratedSecurity,
                    UserName,
                    Password);
                TestFailed = !result.Success;
                TestMessage = result.Success ? "Connection succeeded." : result.Message;
                return result;
            }
            finally
            {
                IsTesting = false;
            }
        }

        /// <summary>Asks the server for its database names so the picker can never offer a wrong one.</summary>
        public List<string> LoadDatabases()
        {
            IsTesting = true;
            TestMessage = "Reading the database list…";
            TestFailed = false;
            try
            {
                string error;
                List<string> names = SqlConnectionDiagnostics.ListDatabases(BuildConnectionString(), out error);
                if (error != null)
                {
                    TestFailed = true;
                    TestMessage = error;
                }
                else
                {
                    TestMessage = names.Count + " database(s) found.";
                }

                return names;
            }
            finally
            {
                IsTesting = false;
            }
        }

        public ConnectionProfile ToProfile(ISecretProtector protector)
        {
            string protectedPassword = null;
            if (RememberPassword && !IntegratedSecurity && !string.IsNullOrEmpty(Password) && protector != null)
            {
                protectedPassword = protector.Protect(Password);
            }

            return new ConnectionProfile
            {
                Server = Server,
                Database = Database,
                IntegratedSecurity = IntegratedSecurity,
                UserName = UserName,
                ProtectedPassword = protectedPassword
            };
        }

        public void ApplyProfile(ConnectionProfile profile, ISecretProtector protector)
        {
            if (profile == null)
            {
                return;
            }

            Server = profile.Server;
            Database = profile.Database;
            IntegratedSecurity = profile.IntegratedSecurity;
            UserName = profile.UserName;
            string saved = profile.GetPassword(protector);
            if (!string.IsNullOrEmpty(saved))
            {
                Password = saved;
            }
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
            catch (ArgumentException)
            {
                // A hand-edited or corrupted entry just leaves the fields empty.
            }
        }
    }
}
