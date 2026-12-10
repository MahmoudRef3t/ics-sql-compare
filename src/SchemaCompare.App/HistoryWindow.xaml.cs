using System.Windows;
using SchemaCompare.Desktop.ViewModels;

namespace SchemaCompare.App
{
    public partial class HistoryWindow : Window
    {
        private readonly MainViewModel _viewModel;

        public HistoryWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            viewModel.RefreshHistory();
        }

        private void OnClear(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, "Clear the whole history file?", "ICS SQL COMPARE", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _viewModel.ClearHistory();
            }
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
