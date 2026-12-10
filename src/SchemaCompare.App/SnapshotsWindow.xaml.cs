using System.Windows;
using SchemaCompare.Desktop.ViewModels;

namespace SchemaCompare.App
{
    public partial class SnapshotsWindow : Window
    {
        private readonly MainViewModel _viewModel;

        public SnapshotsWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            viewModel.RefreshSnapshots();
        }

        private void OnSave(object sender, RoutedEventArgs e)
        {
            _viewModel.SaveSnapshot(_viewModel.NewSnapshotName);
        }

        private void OnDelete(object sender, RoutedEventArgs e)
        {
            if (_viewModel.SelectedSnapshot == null)
            {
                return;
            }

            if (MessageBox.Show(this, "Delete this snapshot?", "ICS SQL COMPARE", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _viewModel.DeleteSnapshot(_viewModel.SelectedSnapshot);
            }
        }

        private void OnCompare(object sender, RoutedEventArgs e)
        {
            _viewModel.CompareSnapshotWithTarget(_viewModel.SelectedSnapshot);
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
