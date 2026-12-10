using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace SchemaCompare.Core.History
{
    /// <summary>
    /// Append-only history file (one JSON object per line). Appending keeps the write cheap and
    /// means a truncated last line costs one entry, never the whole file.
    /// </summary>
    public sealed class HistoryStore
    {
        private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = false
        };

        private readonly object _gate = new object();

        public HistoryStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("A history path is required.", "filePath");
            }

            FilePath = filePath;
        }

        public string FilePath { get; private set; }

        public void Append(ComparisonHistoryEntry entry)
        {
            if (entry == null)
            {
                return;
            }

            lock (_gate)
            {
                string folder = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                string line = JsonSerializer.Serialize(entry, SerializerOptions);
                File.AppendAllText(FilePath, line + Environment.NewLine, Encoding.UTF8);
            }
        }

        /// <summary>Newest first. Unreadable lines are skipped instead of failing the whole list.</summary>
        public List<ComparisonHistoryEntry> Read(int limit = 200)
        {
            var entries = new List<ComparisonHistoryEntry>();
            if (!File.Exists(FilePath))
            {
                return entries;
            }

            string[] lines;
            try
            {
                lines = File.ReadAllLines(FilePath, Encoding.UTF8);
            }
            catch (IOException)
            {
                return entries;
            }
            catch (UnauthorizedAccessException)
            {
                return entries;
            }

            for (int index = lines.Length - 1; index >= 0 && entries.Count < limit; index--)
            {
                string line = lines[index].Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                try
                {
                    ComparisonHistoryEntry entry = JsonSerializer.Deserialize<ComparisonHistoryEntry>(line, SerializerOptions);
                    if (entry != null)
                    {
                        entries.Add(entry);
                    }
                }
                catch (JsonException)
                {
                    // A half-written line from a crash is skipped.
                }
            }

            return entries;
        }

        public void Clear()
        {
            lock (_gate)
            {
                if (File.Exists(FilePath))
                {
                    File.Delete(FilePath);
                }
            }
        }

        public static string FormatTimestamp(DateTime utc)
        {
            return utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture);
        }
    }
}
