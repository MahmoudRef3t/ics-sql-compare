namespace SchemaCompare.Desktop.Settings
{
    public interface ISettingsStore
    {
        AppSettings Load();

        void Save(AppSettings settings);
    }
}
