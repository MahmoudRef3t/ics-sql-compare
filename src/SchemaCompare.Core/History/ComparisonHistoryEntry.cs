using System;

namespace SchemaCompare.Core.History
{
    public enum HistoryKind
    {
        Schema = 0,
        Data = 1
    }

    /// <summary>One finished comparison, kept so the user can look back at what was done when.</summary>
    public sealed class ComparisonHistoryEntry
    {
        public DateTime TimestampUtc { get; set; }

        public HistoryKind Kind { get; set; }

        public string SourceLabel { get; set; }

        public string TargetLabel { get; set; }

        public int ObjectsCompared { get; set; }

        public int ChangedObjects { get; set; }

        public int RowChanges { get; set; }

        public int StatementCount { get; set; }

        public int DestructiveCount { get; set; }

        public bool Applied { get; set; }

        public int AppliedStatements { get; set; }

        public bool AppliedSuccessfully { get; set; }

        public long DurationMs { get; set; }

        public string Notes { get; set; }

        /// <summary>Local, ready to show. Kept here so the XAML binds a string, not a format expression.</summary>
        public string When
        {
            get { return TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"); }
        }

        public string Summary
        {
            get
            {
                string what = Kind == HistoryKind.Schema
                    ? ChangedObjects + " changed of " + ObjectsCompared + " objects"
                    : RowChanges + " row changes";

                return what + " · " + StatementCount + " statements" + (Applied ? " · applied" : string.Empty);
            }
        }
    }
}
