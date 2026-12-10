using System;
using System.Windows;
using System.Windows.Media;
using SchemaCompare.Desktop.Settings;

namespace SchemaCompare.App
{
    /// <summary>
    /// Puts the picked accent over the theme's own brushes. It is a second dictionary on top of the
    /// theme one, so switching between dark and light keeps the accent the user chose.
    /// </summary>
    internal static class AccentManager
    {
        private static ResourceDictionary _current;

        public static void Apply(AccentOption option)
        {
            if (option == null || Application.Current == null)
            {
                return;
            }

            var dictionary = new ResourceDictionary();
            dictionary["Brush.Accent"] = Frozen(option.Hex);
            dictionary["Brush.AccentDeep"] = Frozen(option.DeepHex);

            var dictionaries = Application.Current.Resources.MergedDictionaries;
            if (_current != null)
            {
                dictionaries.Remove(_current);
            }

            dictionaries.Add(dictionary);
            _current = dictionary;
        }

        private static SolidColorBrush Frozen(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }
    }
}
