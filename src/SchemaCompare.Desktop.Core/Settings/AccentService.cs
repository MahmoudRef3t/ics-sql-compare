using System;

namespace SchemaCompare.Desktop.Settings
{
    /// <summary>
    /// Holds the accent colour and saves it on every change, the same way the theme works, so the
    /// next launch opens in the colour the user picked.
    /// </summary>
    public sealed class AccentService
    {
        private readonly SettingsService _settings;

        public AccentService(SettingsService settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            _settings = settings;
        }

        public AccentOption Current
        {
            get { return AccentPalette.Find(_settings.Current.AccentColor); }
        }

        public event EventHandler AccentChanged;

        public void Set(string hex)
        {
            AccentOption option = AccentPalette.Find(hex);
            if (string.Equals(_settings.Current.AccentColor, option.Hex, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _settings.Current.AccentColor = option.Hex;
            _settings.Save();

            EventHandler handler = AccentChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
