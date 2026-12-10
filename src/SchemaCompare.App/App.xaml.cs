using System;
using System.Windows;
using System.Windows.Threading;
using SchemaCompare.Desktop.Schema;
using SchemaCompare.Desktop.Settings;
using SchemaCompare.Desktop.ViewModels;

namespace SchemaCompare.App
{
    public partial class App : Application
    {
        private SettingsService _settings;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

            try
            {
                _settings = new SettingsService(new SettingsFileStore(SettingsFileStore.DefaultPath));
                var themes = new ThemeService(_settings);
                ThemeManager.Apply(themes.Current);

                var viewModel = new MainViewModel(new SqlSchemaProvider(), _settings, themes, new SqlDataProvider());
                themes.ThemeChanged += delegate { ThemeManager.Apply(themes.Current); };

                // First run: show the demo comparison so the window is never an empty shell.
                if (string.IsNullOrEmpty(_settings.Current.SourceConnectionString)
                    && string.IsNullOrEmpty(_settings.Current.TargetConnectionString))
                {
                    viewModel.LoadDemo();
                }

                var window = new MainWindow(viewModel, _settings);
                MainWindow = window;
                window.Show();
            }
            catch (Exception ex)
            {
                Report("The window could not be opened.", ex);
                Shutdown(1);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                if (_settings != null)
                {
                    _settings.Save();
                }
            }
            catch (Exception)
            {
                // Never let a settings write stop the app from closing.
            }

            base.OnExit(e);
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Report("Something went wrong.", e.Exception);
            e.Handled = true;
        }

        private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Report("Something went wrong.", e.ExceptionObject as Exception);
        }

        private static void Report(string headline, Exception error)
        {
            string detail = error == null ? "(no details)" : error.ToString();
            try
            {
                MessageBox.Show(
                    headline + Environment.NewLine + Environment.NewLine + detail,
                    "ICS SQL COMPARE 1.0",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception)
            {
                // If even the message box fails there is nothing left to do.
            }
        }
    }
}
