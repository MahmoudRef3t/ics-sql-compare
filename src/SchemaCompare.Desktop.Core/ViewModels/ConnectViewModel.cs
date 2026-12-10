using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using SchemaCompare.Desktop.Mvvm;
using SchemaCompare.Desktop.Security;
using SchemaCompare.Desktop.Settings;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>
    /// The screen that opens before anything else: pick a server, pick a database from the server's
    /// own list, test it, and only then start comparing. Nothing here touches a database except when
    /// the user presses Test, Load or Connect.
    /// </summary>
    public sealed class ConnectViewModel : ObservableObject
    {
        private const int RecentLimit = 6;

        private readonly SettingsService _settings;
        private readonly ISecretProtector _protector;
        private readonly AccentService _accents;
        private readonly ThemeService _themes;
        private string _errorMessage = string.Empty;
        private bool _isBusy;
        private string _statusText = "Pick the source and the target database.";

        public ConnectViewModel(
            SettingsService settings,
            ISecretProtector protector,
            ConnectionViewModel source,
            ConnectionViewModel target,
            AccentService accents = null,
            ThemeService themes = null)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            _settings = settings;
            _protector = protector ?? new PlainSecretProtector();
            Source = source ?? new ConnectionViewModel();
            Target = target ?? new ConnectionViewModel();

            _accents = accents;
            _themes = themes;
            ToggleThemeCommand = new RelayCommand(ToggleTheme);
            Accents = new ObservableCollection<AccentChoice>();
            foreach (AccentOption option in AccentPalette.All)
            {
                Accents.Add(new AccentChoice(option));
            }

            Recent = new ObservableCollection<ConnectionProfile>();
            SourceDatabases = new ObservableCollection<string>();
            TargetDatabases = new ObservableCollection<string>();

            TestSourceCommand = new AsyncRelayCommand(TestSourceAsync, () => !IsBusy);
            TestTargetCommand = new AsyncRelayCommand(TestTargetAsync, () => !IsBusy);
            LoadSourceDatabasesCommand = new AsyncRelayCommand(LoadSourceDatabasesAsync, () => !IsBusy);
            LoadTargetDatabasesCommand = new AsyncRelayCommand(LoadTargetDatabasesAsync, () => !IsBusy);
            ConnectCommand = new AsyncRelayCommand(ConnectAsync, () => !IsBusy);
            SwapCommand = new RelayCommand(SwapSides, () => !IsBusy);
        }

        public ConnectionViewModel Source { get; private set; }

        public ConnectionViewModel Target { get; private set; }

        public ObservableCollection<ConnectionProfile> Recent { get; private set; }

        public ObservableCollection<string> SourceDatabases { get; private set; }

        public ObservableCollection<string> TargetDatabases { get; private set; }

        public AsyncRelayCommand TestSourceCommand { get; private set; }

        public AsyncRelayCommand TestTargetCommand { get; private set; }

        public AsyncRelayCommand LoadSourceDatabasesCommand { get; private set; }

        public AsyncRelayCommand LoadTargetDatabasesCommand { get; private set; }

        public AsyncRelayCommand ConnectCommand { get; private set; }

        public RelayCommand SwapCommand { get; private set; }

        /// <summary>Day/night switch in the header; the choice is saved by the theme service.</summary>
        public RelayCommand ToggleThemeCommand { get; private set; }

        public string ProductTitle
        {
            get { return Core.ProductInfo.Title; }
        }

        public string ProductVersion
        {
            get { return Core.ProductInfo.Version; }
        }

        public bool IsDarkTheme
        {
            get { return _themes != null && _themes.Current == AppTheme.Dark; }
        }

        private void ToggleTheme()
        {
            if (_themes == null)
            {
                return;
            }

            _themes.Toggle();
            OnPropertyChanged("IsDarkTheme");
        }

        /// <summary>The swatches in the header, one per accent colour.</summary>
        public ObservableCollection<AccentChoice> Accents { get; private set; }

        /// <summary>Raised when both sides are ready and the user pressed Connect.</summary>
        public event EventHandler ConnectRequested;

        public bool RememberPasswords
        {
            get { return _settings.Current.RememberPasswords; }
            set
            {
                if (_settings.Current.RememberPasswords == value)
                {
                    return;
                }

                _settings.Current.RememberPasswords = value;
                OnPropertyChanged("RememberPasswords");
            }
        }

        public string ErrorMessage
        {
            get { return _errorMessage; }
            private set
            {
                if (SetProperty(ref _errorMessage, value))
                {
                    OnPropertyChanged("HasError");
                }
            }
        }

        public bool HasError
        {
            get { return !string.IsNullOrEmpty(_errorMessage); }
        }

        /// <summary>True when there is at least one remembered connection to offer.</summary>
        public bool HasRecent
        {
            get { return Recent.Count > 0; }
        }

        public bool IsBusy
        {
            get { return _isBusy; }
            private set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    OnPropertyChanged("IsIdle");
                    ConnectCommand.RaiseCanExecuteChanged();
                    TestSourceCommand.RaiseCanExecuteChanged();
                    TestTargetCommand.RaiseCanExecuteChanged();
                    LoadSourceDatabasesCommand.RaiseCanExecuteChanged();
                    LoadTargetDatabasesCommand.RaiseCanExecuteChanged();
                    SwapCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public bool IsIdle
        {
            get { return !_isBusy; }
        }

        public string StatusText
        {
            get { return _statusText; }
            private set { SetProperty(ref _statusText, value); }
        }

        /// <summary>Fills the screen from the saved settings; called when the window is shown.</summary>
        public void Load()
        {
            Recent.Clear();
            foreach (ConnectionProfile profile in _settings.Current.RecentConnections)
            {
                Recent.Add(profile);
            }

            Source.LoadFrom(_settings.Current.SourceConnectionString);
            Target.LoadFrom(_settings.Current.TargetConnectionString);

            // The connection string is stored without the password; the remembered profile carries it
            // DPAPI-protected, so the box comes back filled the way the user left it.
            RestorePassword(Source);
            RestorePassword(Target);
            SyncAccentSelection();
            Source.RememberPassword = _settings.Current.RememberPasswords;
            Target.RememberPassword = _settings.Current.RememberPasswords;
            OnPropertyChanged("RememberPasswords");
            OnPropertyChanged("HasRecent");
        }

        private void RestorePassword(ConnectionViewModel side)
        {
            if (string.IsNullOrEmpty(side.Server) || string.IsNullOrEmpty(side.UserName))
            {
                return;
            }

            foreach (ConnectionProfile profile in _settings.Current.RecentConnections)
            {
                if (string.Equals(profile.Server, side.Server, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(profile.Database, side.Database, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(profile.UserName, side.UserName, StringComparison.OrdinalIgnoreCase))
                {
                    string saved = profile.GetPassword(_protector);
                    if (!string.IsNullOrEmpty(saved))
                    {
                        side.Password = saved;
                    }

                    return;
                }
            }
        }

        /// <summary>Swaps the two sides, so the same pair can be compared the other way round.</summary>
        public void SwapSides()
        {
            string server = Source.Server;
            string database = Source.Database;
            bool integrated = Source.IntegratedSecurity;
            string user = Source.UserName;
            string password = Source.Password;

            Source.Server = Target.Server;
            Source.Database = Target.Database;
            Source.IntegratedSecurity = Target.IntegratedSecurity;
            Source.UserName = Target.UserName;
            Source.Password = Target.Password;

            Target.Server = server;
            Target.Database = database;
            Target.IntegratedSecurity = integrated;
            Target.UserName = user;
            Target.Password = password;

            StatusText = "Swapped: the source is now on the right.";
        }

        /// <summary>Remembers the picked accent so the next launch keeps it.</summary>
        public void SelectAccent(AccentChoice choice)
        {
            if (choice == null || _accents == null)
            {
                return;
            }

            _accents.Set(choice.Hex);
            SyncAccentSelection();
        }

        private void SyncAccentSelection()
        {
            string current = _accents == null ? AccentPalette.DefaultHex : _accents.Current.Hex;
            foreach (AccentChoice choice in Accents)
            {
                choice.IsSelected = string.Equals(choice.Hex, current, StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>The remembered connection picked for the source side, if any.</summary>
        public ConnectionProfile SourceRecent
        {
            get { return null; }
            set
            {
                if (value != null)
                {
                    UseRecent(value, false);
                }
            }
        }

        /// <summary>The remembered connection picked for the target side, if any.</summary>
        public ConnectionProfile TargetRecent
        {
            get { return null; }
            set
            {
                if (value != null)
                {
                    UseRecent(value, true);
                }
            }
        }

        /// <summary>Offers one of the remembered connections to the given side.</summary>
        public void UseRecent(ConnectionProfile profile, bool forTarget)
        {
            if (profile == null)
            {
                return;
            }

            if (forTarget)
            {
                Target.ApplyProfile(profile, _protector);
            }
            else
            {
                Source.ApplyProfile(profile, _protector);
            }
        }

        private async Task TestSourceAsync()
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            try
            {
                await Task.Run(delegate { Source.Test(); });
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task TestTargetAsync()
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            try
            {
                await Task.Run(delegate { Target.Test(); });
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadSourceDatabasesAsync()
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            try
            {
                List<string> names = await Task.Run(delegate { return Source.LoadDatabases(); });
                Fill(SourceDatabases, names);
                StatusText = names.Count == 0 ? "No databases came back from the server." : "Pick the source database.";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadTargetDatabasesAsync()
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            try
            {
                List<string> names = await Task.Run(delegate { return Target.LoadDatabases(); });
                Fill(TargetDatabases, names);
                StatusText = names.Count == 0 ? "No databases came back from the server." : "Pick the target database.";
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>Verifies both sides for real, then lets the window start the comparison.</summary>
        private async Task ConnectAsync()
        {
            ErrorMessage = string.Empty;
            if (!Source.IsConfigured || !Target.IsConfigured)
            {
                ErrorMessage = "A server and a database are needed on both sides.";
                return;
            }

            IsBusy = true;
            StatusText = "Checking both connections…";
            try
            {
                ConnectionTestResultPair results = await Task.Run(delegate
                {
                    return new ConnectionTestResultPair { Source = Source.Test(), Target = Target.Test() };
                });

                if (!results.Source.Success)
                {
                    ErrorMessage = "Source: " + results.Source.Message;
                    return;
                }

                if (!results.Target.Success)
                {
                    ErrorMessage = "Target: " + results.Target.Message;
                    return;
                }

                Persist();
                StatusText = "Connected.";
                EventHandler handler = ConnectRequested;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>Remembers the two connections (password only when allowed) and the recent list.</summary>
        public void Persist()
        {
            _settings.Current.SourceConnectionString = Source.BuildPersistedConnectionString();
            _settings.Current.TargetConnectionString = Target.BuildPersistedConnectionString();
            Remember(Source.ToProfile(_protector));
            Remember(Target.ToProfile(_protector));
            _settings.Save();
        }

        private void Remember(ConnectionProfile profile)
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.Server))
            {
                return;
            }

            for (int index = _settings.Current.RecentConnections.Count - 1; index >= 0; index--)
            {
                ConnectionProfile existing = _settings.Current.RecentConnections[index];
                if (string.Equals(existing.Server, profile.Server, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(existing.Database, profile.Database, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(existing.UserName, profile.UserName, StringComparison.OrdinalIgnoreCase))
                {
                    _settings.Current.RecentConnections.RemoveAt(index);
                }
            }

            _settings.Current.RecentConnections.Insert(0, profile);
            while (_settings.Current.RecentConnections.Count > RecentLimit)
            {
                _settings.Current.RecentConnections.RemoveAt(_settings.Current.RecentConnections.Count - 1);
            }

            Recent.Clear();
            foreach (ConnectionProfile item in _settings.Current.RecentConnections)
            {
                Recent.Add(item);
            }

            OnPropertyChanged("HasRecent");
        }

        private static void Fill(ObservableCollection<string> target, List<string> values)
        {
            target.Clear();
            foreach (string value in values)
            {
                target.Add(value);
            }
        }

        private sealed class ConnectionTestResultPair
        {
            public SchemaCompare.Core.Sql.ConnectionTestResult Source { get; set; }

            public SchemaCompare.Core.Sql.ConnectionTestResult Target { get; set; }
        }
    }
}
