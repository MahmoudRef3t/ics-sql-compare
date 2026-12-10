using System;
using System.Windows;
using SchemaCompare.Desktop.ViewModels;

namespace SchemaCompare.App
{
    public partial class ApplyWindow : Window
    {
        private readonly ApplyViewModel _viewModel;

        public ApplyWindow(ApplyViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            viewModel.Finished += OnFinished;
        }

        /// <summary>True when the script ran and committed.</summary>
        public bool Succeeded
        {
            get { return _viewModel.Result != null && _viewModel.Result.Success; }
        }

        private void OnFinished(object sender, EventArgs e)
        {
            // Stay open so the user can read the log; the button turns into a plain Close.
            if (_viewModel.Result != null && _viewModel.Result.Success)
            {
                DialogResult = true;
            }
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
