using SchemaCompare.Desktop.Security;

namespace SchemaCompare.Desktop.Settings
{
    /// <summary>One remembered connection: everything except the password, which is protected separately.</summary>
    public sealed class ConnectionProfile
    {
        public string Server { get; set; }

        public string Database { get; set; }

        public bool IntegratedSecurity { get; set; }

        public string UserName { get; set; }

        /// <summary>DPAPI-protected password, or null when the user chose not to store it.</summary>
        public string ProtectedPassword { get; set; }

        public string Caption
        {
            get
            {
                string login = IntegratedSecurity ? "Windows auth" : (string.IsNullOrEmpty(UserName) ? "SQL auth" : UserName);
                return (Server ?? string.Empty) + " / " + (Database ?? string.Empty) + "  (" + login + ")";
            }
        }

        /// <summary>The one-line label the per-side picker shows: database and login, no server.</summary>
        public string ShortCaption
        {
            get
            {
                string login = IntegratedSecurity ? "Windows" : (string.IsNullOrEmpty(UserName) ? "SQL" : UserName);
                string database = string.IsNullOrEmpty(Database) ? "(no database)" : Database;
                return database + " \u00b7 " + login;
            }
        }

        public string GetPassword(ISecretProtector protector)
        {
            if (string.IsNullOrEmpty(ProtectedPassword) || protector == null)
            {
                return null;
            }

            return protector.Unprotect(ProtectedPassword);
        }
    }
}
