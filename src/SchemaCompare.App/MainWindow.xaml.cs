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

        private void OnExportRequested(object sender, System.EventArgs e)
        {
            var viewModel = DataContext as MainViewModel;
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

        private void OnSourcePasswordChanged(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = DataContext as MainViewModel;
            if (viewModel != null)
            {
                viewModel.Source.Password = ((PasswordBox)sender).Password;
            }
        }

        private void OnTargetPasswordChanged(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = DataContext as MainViewModel;
            if (viewModel != null)
            {
                viewModel.Target.Password = ((PasswordBox)sender).Password;
            }
        }
    }
}
