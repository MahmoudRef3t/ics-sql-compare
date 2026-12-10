namespace SchemaCompare.Desktop.Settings
{
    /// <summary>Everything the app remembers between runs.</summary>
    public sealed class AppSettings
    {
        public AppTheme Theme { get; set; } = AppTheme.Dark;

        public string SourceConnectionString { get; set; }

        public string TargetConnectionString { get; set; }

        public double WindowWidth { get; set; } = 1280;

        public double WindowHeight { get; set; } = 820;

        public bool WindowMaximized { get; set; }
    }
}
