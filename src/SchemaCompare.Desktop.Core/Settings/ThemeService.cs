using System;

namespace SchemaCompare.Desktop.Settings
{
    /// <summary>
    /// Holds the current skin and persists every change, so the next launch opens in the same one.
    /// The WPF layer only listens to ThemeChanged and swaps its resource dictionary.
    /// </summary>
    public sealed class ThemeService
    {
        private readonly SettingsService _settings;

        public ThemeService(SettingsService settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            _settings = settings;
        }

        public AppTheme Current
        {
            get { return _settings.Current.Theme; }
        }

        public event EventHandler ThemeChanged;

        public void Toggle()
        {
            Set(Current == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark);
        }

        public void Set(AppTheme theme)
        {
            if (_settings.Current.Theme == theme)
            {
                return;
            }

            _settings.Current.Theme = theme;
            _settings.Save();
            EventHandler handler = ThemeChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
