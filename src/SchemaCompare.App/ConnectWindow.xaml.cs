using System;
using System.Windows;
using System.Windows.Controls;
using SchemaCompare.Desktop.Settings;
using SchemaCompare.Desktop.ViewModels;

namespace SchemaCompare.App
{
    public partial class ConnectWindow : Window
    {
        private readonly ConnectViewModel _viewModel;

        public ConnectWindow(ConnectViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            viewModel.Load();
            viewModel.ConnectRequested += OnConnectRequested;
            viewModel.DemoRequested += OnDemoRequested;

            Loaded += delegate
            {
                if (!string.IsNullOrEmpty(viewModel.Source.Password))
                {
                    SourcePassword.Password = viewModel.Source.Password;
                }

                if (!string.IsNullOrEmpty(viewModel.Target.Password))
                {
                    TargetPassword.Password = viewModel.Target.Password;
                }
            };
        }

        /// <summary>True when the user asked for the demo data instead of a real connection.</summary>
        public bool DemoRequested { get; private set; }

        private void OnConnectRequested(object sender, EventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void OnDemoRequested(object sender, EventArgs e)
        {
            DemoRequested = true;
            DialogResult = false;
            Close();
        }

        private void OnSourcePasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.Source.Password = ((PasswordBox)sender).Password;
        }

        private void OnTargetPasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.Target.Password = ((PasswordBox)sender).Password;
        }

        private void OnRecentClick(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var profile = button == null ? null : button.Tag as ConnectionProfile;
            if (profile == null)
            {
                return;
            }

            // Ctrl-click fills the target side, a plain click fills the source side.
            bool forTarget = (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control;
            _viewModel.UseRecent(profile, forTarget);

            if (forTarget && !string.IsNullOrEmpty(_viewModel.Target.Password))
            {
                TargetPassword.Password = _viewModel.Target.Password;
            }
            else if (!forTarget && !string.IsNullOrEmpty(_viewModel.Source.Password))
            {
                SourcePassword.Password = _viewModel.Source.Password;
            }
        }
    }
}
