using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using SchemaCompare.Desktop.Settings;
using SchemaCompare.Desktop.ViewModels;

namespace SchemaCompare.App
{
    public partial class MainWindow : Window
    {
        private readonly SettingsService _settings;

        public MainWindow(MainViewModel viewModel, SettingsService settings)
        {
            InitializeComponent();

            _settings = settings;
            DataContext = viewModel;

            if (settings.Current.WindowWidth >= MinWidth)
            {
                Width = settings.Current.WindowWidth;
            }

            if (settings.Current.WindowHeight >= MinHeight)
            {
                Height = settings.Current.WindowHeight;
            }

            if (settings.Current.WindowMaximized)
            {
                WindowState = WindowState.Maximized;
            }

            viewModel.ExportRequested += OnExportRequested;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            MainViewModel viewModel = DataContext as MainViewModel;
            if (viewModel != null)
            {
                viewModel.ExportRequested -= OnExportRequested;
            }

            if (_settings != null)
            {
                _settings.Current.WindowMaximized = WindowState == WindowState.Maximized;
                if (WindowState == WindowState.Normal)
                {
                    _settings.Current.WindowWidth = ActualWidth;
                    _settings.Current.WindowHeight = ActualHeight;
                }

                _settings.Save();
            }

            base.OnClosing(e);
        }

        private MainViewModel ViewModel
        {
            get { return DataContext as MainViewModel; }
        }

        private void OnExportRequested(object sender, EventArgs e)
        {
            MainViewModel viewModel = ViewModel;
            if (viewModel == null)
            {
                return;
            }

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Save sync script",
                Filter = "SQL script (*.sql)|*.sql|All files (*.*)|*.*",
                FileName = "schema-sync.sql",
                AddExtension = true,
                DefaultExt = ".sql"
            };

            if (dialog.ShowDialog(this) == true)
            {
                viewModel.ExportScriptTo(dialog.FileName);
            }
        }

        private void OnConnections(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = ViewModel;
            if (viewModel == null)
            {
                return;
            }

            var window = new ConnectWindow(viewModel.CreateConnectViewModel()) { Owner = this };
            bool? result = window.ShowDialog();
            if (result == true)
            {
                viewModel.CompareCommand.Execute(null);
            }

        }

        private void OnApply(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = ViewModel;
            if (viewModel == null)
            {
                return;
            }

            ApplyViewModel apply = viewModel.CreateApplyViewModel();
            if (apply.StatementCount == 0)
            {
                MessageBox.Show(this, "Nothing is ticked, so there is nothing to apply.", "ICS SQL COMPARE", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = new ConfirmApplyWindow(apply) { Owner = this };
            if (confirm.ShowDialog() != true)
            {
                return;
            }

            var window = new ApplyWindow(apply) { Owner = this };
            window.ShowDialog();
            if (window.Succeeded)
            {
                viewModel.CompareCommand.Execute(null);
            }
        }

        private void OnSnapshots(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = ViewModel;
            if (viewModel != null)
            {
                new SnapshotsWindow(viewModel) { Owner = this }.ShowDialog();
            }
        }

        private void OnHistory(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = ViewModel;
            if (viewModel != null)
            {
                new HistoryWindow(viewModel) { Owner = this }.ShowDialog();
            }
        }

        private void OnReport(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = ViewModel;
            if (viewModel == null)
            {
                return;
            }

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Save report",
                Filter = "HTML report (*.html)|*.html|Excel (CSV) (*.csv)|*.csv",
                FileName = viewModel.IsDataTab ? "data-report.html" : "schema-report.html",
                AddExtension = true,
                DefaultExt = ".html"
            };

            if (dialog.ShowDialog(this) == true)
            {
                viewModel.ExportReport(dialog.FileName, true);
            }
        }

        /// <summary>Fills the picker from the server itself the moment the list opens.</summary>
        private void OnSourceDatabasePickerOpened(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = ViewModel;
            if (viewModel != null && viewModel.LoadSourceDatabasesCommand.CanExecute(null))
            {
                viewModel.LoadSourceDatabasesCommand.Execute(null);
            }
        }

        private void OnTargetDatabasePickerOpened(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = ViewModel;
            if (viewModel != null && viewModel.LoadTargetDatabasesCommand.CanExecute(null))
            {
                viewModel.LoadTargetDatabasesCommand.Execute(null);
            }
        }

        private void OnSourcePasswordChanged(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = ViewModel;
            if (viewModel != null)
            {
                viewModel.Source.Password = ((PasswordBox)sender).Password;
            }
        }

        private void OnTargetPasswordChanged(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = ViewModel;
            if (viewModel != null)
            {
                viewModel.Target.Password = ((PasswordBox)sender).Password;
            }
        }
    }
}
