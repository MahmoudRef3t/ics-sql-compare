namespace SchemaCompare.Desktop.Settings
{
    /// <summary>Used by design-time data and by tests so nothing touches the real settings file.</summary>
    public sealed class InMemorySettingsStore : ISettingsStore
    {
        private AppSettings _settings = new AppSettings();

        public AppSettings Load()
        {
            return _settings;
        }

        public void Save(AppSettings settings)
        {
            _settings = settings;
        }
    }
}
