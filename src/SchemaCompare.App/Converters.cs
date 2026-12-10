using System;
using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace SchemaCompare.App
{
    /// <summary>Shows the user/password boxes only when Windows authentication is off.</summary>
    public sealed class InverseBooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool flag = value is bool && (bool)value;
            return flag ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is Visibility && (Visibility)value == Visibility.Collapsed;
        }
    }

    /// <summary>Shows the placeholder of a search box only while the box is empty.</summary>
    public sealed class EmptyTextToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string text = value as string;
            return string.IsNullOrEmpty(text) ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    /// <summary>
    /// The little arrow on a section header: down when the section is open, right when it is folded.
    /// Takes the section name and the list of folded section names.
    /// </summary>
    public sealed class GroupChevronConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2 || values[0] == null)
            {
                return "\u25BE";
            }

            string name = values[0].ToString();
            var collapsed = values[1] as IEnumerable;
            if (collapsed != null)
            {
                foreach (object item in collapsed)
                {
                    if (item != null && item.ToString() == name)
                    {
                        return "\u25B8";
                    }
                }
            }

            return "\u25BE";
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
