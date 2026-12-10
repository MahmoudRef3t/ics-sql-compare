using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace SchemaCompare.Desktop.Settings
{
    /// <summary>
    /// Plain key=value file in the user's AppData. Deliberately dependency free so the same build
    /// works on .NET Framework 4.8 and .NET 8 without pulling a JSON package into the 4.8 target.
    /// A corrupt or missing file falls back to defaults instead of failing to start.
    /// </summary>
    public sealed class SettingsFileStore : ISettingsStore
    {
        private const string ThemeKey = "theme";
        private const string AccentKey = "accent";
        private const string SourceKey = "source";
        private const string TargetKey = "target";
        private const string WidthKey = "windowwidth";
        private const string HeightKey = "windowheight";
        private const string MaximizedKey = "windowmaximized";
        private const string RecentKey = "recent";
        private const string BackupFolderKey = "backupfolder";
        private const string TakeBackupKey = "takebackup";
        private const string RememberPasswordsKey = "rememberpasswords";

        private static readonly JsonSerializerOptions RecentOptions = new JsonSerializerOptions
        {
            WriteIndented = false
        };

        public SettingsFileStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("A settings path is required.", "filePath");
            }

            FilePath = filePath;
        }

        public string FilePath { get; private set; }

        public static string DefaultPath
        {
            get
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ICS SQL COMPARE");
                return Path.Combine(folder, "settings.ini");
            }
        }

        public AppSettings Load()
        {
            var settings = new AppSettings();
            if (!File.Exists(FilePath))
            {
                return settings;
            }

            try
            {
                foreach (string rawLine in File.ReadAllLines(FilePath))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    int separator = line.IndexOf('=');
                    if (separator <= 0)
                    {
                        continue;
                    }

                    string key = line.Substring(0, separator).Trim();
                    string value = Unescape(line.Substring(separator + 1).Trim());
                    switch (key.ToLowerInvariant())
                    {
                        case ThemeKey:
                            AppTheme theme;
                            if (Enum.TryParse(value, true, out theme))
                            {
                                settings.Theme = theme;
                            }

                            break;
                        case AccentKey:
                            settings.AccentColor = AccentPalette.Find(value).Hex;
                            break;
                        case SourceKey:
                            settings.SourceConnectionString = value;
                            break;
                        case TargetKey:
                            settings.TargetConnectionString = value;
                            break;
                        case WidthKey:
                            settings.WindowWidth = ReadDouble(value, settings.WindowWidth);
                            break;
                        case HeightKey:
                            settings.WindowHeight = ReadDouble(value, settings.WindowHeight);
                            break;
                        case MaximizedKey:
                            settings.WindowMaximized = string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
                            break;
                        case RecentKey:
                            settings.RecentConnections = ReadRecent(value);
                            break;
                        case BackupFolderKey:
                            settings.BackupFolder = value;
                            break;
                        case TakeBackupKey:
                            settings.TakeBackupBeforeApply = !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);
                            break;
                        case RememberPasswordsKey:
                            settings.RememberPasswords = !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);
                            break;
                    }
                }
            }
            catch (IOException)
            {
                return new AppSettings();
            }
            catch (UnauthorizedAccessException)
            {
                return new AppSettings();
            }

            return settings;
        }

        public void Save(AppSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            string folder = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            var builder = new StringBuilder();
            builder.AppendLine("# ICS SQL COMPARE settings");
            builder.AppendLine(ThemeKey + "=" + settings.Theme.ToString().ToLowerInvariant());
            builder.AppendLine(AccentKey + "=" + AccentPalette.Find(settings.AccentColor).Hex);
            builder.AppendLine(SourceKey + "=" + Escape(settings.SourceConnectionString));
            builder.AppendLine(TargetKey + "=" + Escape(settings.TargetConnectionString));
            builder.AppendLine(WidthKey + "=" + settings.WindowWidth.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine(HeightKey + "=" + settings.WindowHeight.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine(MaximizedKey + "=" + (settings.WindowMaximized ? "true" : "false"));
            builder.AppendLine(RecentKey + "=" + Escape(WriteRecent(settings.RecentConnections)));
            builder.AppendLine(BackupFolderKey + "=" + Escape(settings.BackupFolder));
            builder.AppendLine(TakeBackupKey + "=" + (settings.TakeBackupBeforeApply ? "true" : "false"));
            builder.AppendLine(RememberPasswordsKey + "=" + (settings.RememberPasswords ? "true" : "false"));

            // Write to a temp file first so a crash mid-write cannot leave a half-written config.
            string tempPath = FilePath + ".tmp";
            File.WriteAllText(tempPath, builder.ToString(), Encoding.UTF8);
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }

            File.Move(tempPath, FilePath);
        }

        private static List<ConnectionProfile> ReadRecent(string value)
        {
            var list = new List<ConnectionProfile>();
            if (string.IsNullOrWhiteSpace(value))
            {
                return list;
            }

            try
            {
                List<ConnectionProfile> parsed = JsonSerializer.Deserialize<List<ConnectionProfile>>(value, RecentOptions);
                if (parsed != null)
                {
                    foreach (ConnectionProfile profile in parsed)
                    {
                        if (profile != null && !string.IsNullOrWhiteSpace(profile.Server))
                        {
                            list.Add(profile);
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // A corrupted list costs the history, never the launch.
            }

            return list;
        }

        private static string WriteRecent(List<ConnectionProfile> profiles)
        {
            if (profiles == null || profiles.Count == 0)
            {
                return string.Empty;
            }

            try
            {
                return JsonSerializer.Serialize(profiles, RecentOptions);
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private static double ReadDouble(string value, double fallback)
        {
            double parsed;
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) && parsed > 0)
            {
                return parsed;
            }

            return fallback;
        }

        /// <summary>Connection strings contain ';' and '=', so backslashes and newlines are escaped.</summary>
        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Trim();
        }

        private static string Unescape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(value.Length);
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if (current == '\\' && index + 1 < value.Length)
                {
                    char next = value[++index];
                    if (next == 'r')
                    {
                        builder.Append('\r');
                    }
                    else if (next == 'n')
                    {
                        builder.Append('\n');
                    }
                    else
                    {
                        builder.Append(next);
                    }
                }
                else
                {
                    builder.Append(current);
                }
            }

            return builder.ToString();
        }
    }
}
