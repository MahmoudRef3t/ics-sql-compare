using System;
using System.ComponentModel;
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

            // A remembered connection (or a Swap) puts a password into the view model; the box has to
            // follow it, and the guard keeps the two from bouncing the value back and forth.
            _viewModel.Source.PropertyChanged += OnSourceChanged;
            _viewModel.Target.PropertyChanged += OnTargetChanged;
            _viewModel.ConnectRequested += OnConnectRequested;

            Loaded += delegate
            {
                SyncPassword(SourcePassword, _viewModel.Source.Password);
                SyncPassword(TargetPassword, _viewModel.Target.Password);
            };
        }

        private void OnConnectRequested(object sender, EventArgs e)
        {
            DialogResult = true;
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            // What was typed is worth keeping even when the user closes the screen without connecting.
            _viewModel.Persist();
            base.OnClosed(e);
        }

        private void OnSourceChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Password")
            {
                SyncPassword(SourcePassword, _viewModel.Source.Password);
            }
        }

        private void OnTargetChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Password")
            {
                SyncPassword(TargetPassword, _viewModel.Target.Password);
            }
        }

        private static void SyncPassword(PasswordBox box, string password)
        {
            string next = password ?? string.Empty;
            if (box.Password != next)
            {
                box.Password = next;
            }
        }

        private void OnSourcePasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.Source.Password = ((PasswordBox)sender).Password;
        }

        private void OnTargetPasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.Target.Password = ((PasswordBox)sender).Password;
        }

        private void OnAccentClick(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var choice = button == null ? null : button.DataContext as AccentChoice;
            _viewModel.SelectAccent(choice);
        }

        private void OnSourceRecentChanged(object sender, SelectionChangedEventArgs e)
        {
            var combo = sender as ComboBox;
            var profile = combo == null ? null : combo.SelectedItem as ConnectionProfile;
            if (profile != null)
            {
                _viewModel.UseRecent(profile, false);
            }
        }

        private void OnTargetRecentChanged(object sender, SelectionChangedEventArgs e)
        {
            var combo = sender as ComboBox;
            var profile = combo == null ? null : combo.SelectedItem as ConnectionProfile;
            if (profile != null)
            {
                _viewModel.UseRecent(profile, true);
            }
        }
    }
}
