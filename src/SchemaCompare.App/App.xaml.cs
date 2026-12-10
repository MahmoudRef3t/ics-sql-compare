using System;
using System.Windows;
using System.Windows.Threading;
using SchemaCompare.Desktop.Schema;
using SchemaCompare.Desktop.Security;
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

            // The connect dialog is the first window; without this the app would treat its close as
            // "last window closed" and shut down before the main window exists.
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            try
            {
                _settings = new SettingsService(new SettingsFileStore(AppPaths.SettingsFile));
                var themes = new ThemeService(_settings);
                var accents = new AccentService(_settings);
                ThemeManager.Apply(themes.Current);
                AccentManager.Apply(accents.Current);

                ISecretProtector protector = new DpapiSecretProtector();
                var viewModel = new MainViewModel(
                    new SqlSchemaProvider(),
                    _settings,
                    themes,
                    new SqlDataProvider(),
                    protector,
                    accents);
                themes.ThemeChanged += delegate
                {
                    ThemeManager.Apply(themes.Current);
                    AccentManager.Apply(accents.Current);
                };
                accents.AccentChanged += delegate { AccentManager.Apply(accents.Current); };

                bool connect = false;
                var connectWindow = new ConnectWindow(viewModel.CreateConnectViewModel());
                if (connectWindow.ShowDialog() == true)
                {
                    connect = true;
                }

                var window = new MainWindow(viewModel, _settings);
                MainWindow = window;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                window.Show();

                if (connect)
                {
                    viewModel.CompareCommand.Execute(null);
                }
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
                    SchemaCompare.Core.ProductInfo.Title,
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
