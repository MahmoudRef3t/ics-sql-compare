using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SchemaCompare.Core.Snapshots
{
    /// <summary>Reads and writes snapshot files: one .json file per snapshot, named after the snapshot.</summary>
    public sealed class SchemaSnapshotStore
    {
        private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() }
        };

        public SchemaSnapshotStore(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
            {
                throw new ArgumentException("A snapshot folder is required.", "folderPath");
            }

            FolderPath = folderPath;
        }

        public string FolderPath { get; private set; }

        public string Save(SchemaSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Schema == null)
            {
                throw new ArgumentException("A snapshot with a schema is required.", "snapshot");
            }

            if (!Directory.Exists(FolderPath))
            {
                Directory.CreateDirectory(FolderPath);
            }

            string path = Path.Combine(FolderPath, SafeFileName(snapshot.Name) + ".json");
            File.WriteAllText(path, JsonSerializer.Serialize(snapshot, SerializerOptions));
            return path;
        }

        public SchemaSnapshot Load(string path)
        {
            SchemaSnapshot snapshot = JsonSerializer.Deserialize<SchemaSnapshot>(File.ReadAllText(path), SerializerOptions);
            if (snapshot == null || snapshot.Schema == null)
            {
                throw new InvalidDataException("This file is not an ICS SQL COMPARE snapshot.");
            }

            if (string.IsNullOrEmpty(snapshot.Name))
            {
                snapshot.Name = Path.GetFileNameWithoutExtension(path);
            }

            return snapshot;
        }

        /// <summary>Newest first. A damaged file is reported, not thrown, so one bad file hides nothing.</summary>
        public List<SnapshotFile> List()
        {
            var files = new List<SnapshotFile>();
            if (!Directory.Exists(FolderPath))
            {
                return files;
            }

            foreach (string path in Directory.GetFiles(FolderPath, "*.json"))
            {
                var file = new SnapshotFile { Path = path, Name = Path.GetFileNameWithoutExtension(path) };
                try
                {
                    SchemaSnapshot snapshot = Load(path);
                    file.Snapshot = snapshot;
                    file.Name = snapshot.Name;
                }
                catch (Exception exception)
                {
                    file.Error = exception.Message;
                }

                files.Add(file);
            }

            return files.OrderByDescending(file => file.Snapshot == null ? DateTime.MinValue : file.Snapshot.CapturedAtUtc).ToList();
        }

        public void Delete(SnapshotFile file)
        {
            if (file != null && File.Exists(file.Path))
            {
                File.Delete(file.Path);
            }
        }

        private static string SafeFileName(string name)
        {
            string safe = string.IsNullOrWhiteSpace(name) ? "snapshot" : name;
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                safe = safe.Replace(invalid, '-');
            }

            return safe.Replace(' ', '-');
        }
    }

    /// <summary>One entry in the snapshot list, with the load error when the file is damaged.</summary>
    public sealed class SnapshotFile
    {
        public string Path { get; set; }

        public string Name { get; set; }

        public SchemaSnapshot Snapshot { get; set; }

        public string Error { get; set; }

        public string Caption
        {
            get
            {
                if (Snapshot != null)
                {
                    return Snapshot.Caption;
                }

                return Name + " · unreadable" + (string.IsNullOrEmpty(Error) ? string.Empty : ": " + Error);
            }
        }
    }
}
