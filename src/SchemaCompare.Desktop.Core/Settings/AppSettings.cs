using System.Collections.Generic;

namespace SchemaCompare.Desktop.Settings
{
    /// <summary>Everything the app remembers between runs.</summary>
    public sealed class AppSettings
    {
        /// <summary>A fresh install opens in light; whatever the user picks is saved and wins.</summary>
        public AppTheme Theme { get; set; } = AppTheme.Light;

        /// <summary>The accent colour, as a hex string. Kept between runs.</summary>
        public string AccentColor { get; set; } = AccentPalette.DefaultHex;

        public string SourceConnectionString { get; set; }

        public string TargetConnectionString { get; set; }

        public double WindowWidth { get; set; } = 1280;

        public double WindowHeight { get; set; } = 820;

        public bool WindowMaximized { get; set; }

        /// <summary>The last few connections, newest first, so the picker can offer them back.</summary>
        public List<ConnectionProfile> RecentConnections { get; set; } = new List<ConnectionProfile>();

        /// <summary>Take a backup before applying. On by default: it is the safe choice.</summary>
        public bool TakeBackupBeforeApply { get; set; } = true;

        /// <summary>A folder on the SQL Server machine, not on this one.</summary>
        public string BackupFolder { get; set; }

        /// <summary>When true the password is stored DPAPI-protected; when false it is asked every time.</summary>
        public bool RememberPasswords { get; set; } = true;
    }
}
