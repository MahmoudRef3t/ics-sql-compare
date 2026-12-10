using System;
using System.Windows;
using SchemaCompare.Desktop.Settings;

namespace SchemaCompare.App
{
    /// <summary>
    /// Swaps the one dictionary that holds every brush. Both themes define the same keys, so the
    /// XAML never needs to know which one is loaded.
    /// </summary>
    internal static class ThemeManager
    {
        private static ResourceDictionary _current;

        public static void Apply(AppTheme theme)
        {
            var dictionaries = Application.Current.Resources.MergedDictionaries;
            var next = new ResourceDictionary
            {
                Source = new Uri(
                    theme == AppTheme.Dark ? "Themes/Dark.xaml" : "Themes/Light.xaml",
                    UriKind.Relative)
            };

            if (_current != null)
            {
                dictionaries.Remove(_current);
            }

            dictionaries.Insert(0, next);
            _current = next;
        }
    }
}
