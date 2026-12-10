using System;

namespace SchemaCompare.Desktop.Settings
{
    /// <summary>Owns the in-memory settings object and is the single place that writes them.</summary>
    public sealed class SettingsService
    {
        private readonly ISettingsStore _store;

        public SettingsService(ISettingsStore store)
        {
            if (store == null)
            {
                throw new ArgumentNullException("store");
            }

            _store = store;
            Current = LoadSafely(store);
        }

        public AppSettings Current { get; private set; }

        public void Save()
        {
            try
            {
                _store.Save(Current);
            }
            catch (System.IO.IOException)
            {
                // Losing a settings write must never take the app down.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static AppSettings LoadSafely(ISettingsStore store)
        {
            try
            {
                return store.Load() ?? new AppSettings();
            }
            catch (Exception)
            {
                return new AppSettings();
            }
        }
    }
}
