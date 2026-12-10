using System;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Snapshots
{
    /// <summary>A schema captured at a point in time, so it can be compared later without the server.</summary>
    public sealed class SchemaSnapshot
    {
        public string Name { get; set; }

        public DateTime CapturedAtUtc { get; set; }

        public string SourceLabel { get; set; }

        public string ProductVersion { get; set; }

        public DatabaseSchema Schema { get; set; }

        public int ObjectCount
        {
            get
            {
                if (Schema == null)
                {
                    return 0;
                }

                return Schema.Tables.Count + Schema.ProgrammableObjects.Count + Schema.Sequences.Count + Schema.Synonyms.Count;
            }
        }

        public string Caption
        {
            get
            {
                return Name + " · " + CapturedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm") + " · " + ObjectCount + " objects";
            }
        }
    }
}
