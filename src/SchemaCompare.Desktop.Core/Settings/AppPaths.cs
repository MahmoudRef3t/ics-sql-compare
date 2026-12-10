using System;
using System.IO;

namespace SchemaCompare.Desktop.Settings
{
    /// <summary>Where the app keeps its own files. One place, so nothing scatters across AppData.</summary>
    public static class AppPaths
    {
        public const string FolderName = "ICS SQL COMPARE";

        public static string RootFolder
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    FolderName);
            }
        }

        public static string SettingsFile
        {
            get { return Path.Combine(RootFolder, "settings.ini"); }
        }

        public static string SnapshotFolder
        {
            get { return Path.Combine(RootFolder, "snapshots"); }
        }

        public static string HistoryFile
        {
            get { return Path.Combine(RootFolder, "history.jsonl"); }
        }

        public static string LogFolder
        {
            get { return Path.Combine(RootFolder, "logs"); }
        }
    }
}
