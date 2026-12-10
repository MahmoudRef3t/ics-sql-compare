using System;
using System.Windows;
using System.Windows.Media.Animation;
using SchemaCompare.Desktop.ViewModels;

namespace SchemaCompare.App
{
    /// <summary>
    /// The last question before anything runs on the target. It replaces the plain Windows message
    /// box so it can show the real statements, the destructive count and the rollback promise in the
    /// app's own theme.
    /// </summary>
    public partial class ConfirmApplyWindow : Window
    {
        private readonly ApplyViewModel _apply;

        public ConfirmApplyWindow(ApplyViewModel apply)
        {
            InitializeComponent();
            _apply = apply;
            DataContext = apply;
            Opacity = 0;
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140));
            BeginAnimation(OpacityProperty, fade);

            var rise = new DoubleAnimation(0.97, 1, TimeSpan.FromMilliseconds(160))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, rise);
            CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, rise);
        }

        private void OnApply(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
