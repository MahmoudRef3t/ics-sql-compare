namespace SchemaCompare.Core.Data
{
    /// <summary>Limits and switches for a data comparison. Everything here is a safety rail.</summary>
    public sealed class DataCompareOptions
    {
        /// <summary>Rows read per table per side. Hitting it marks the table truncated.</summary>
        public int MaxRowsPerTable { get; set; } = 20000;

        /// <summary>A single value larger than this (in bytes of text) makes the column manual.</summary>
        public int MaxColumnValueBytes { get; set; } = 1000000;

        /// <summary>Cap on generated statements per table, so a huge diff cannot freeze the UI.</summary>
        public int MaxStatementsPerTable { get; set; } = 5000;

        public bool IncludeInserts { get; set; } = true;

        public bool IncludeUpdates { get; set; } = true;

        public bool IncludeDeletes { get; set; } = true;

        /// <summary>Columns never compared: computed, identity, rowversion and timestamps.</summary>
        public bool SkipComputedAndRowVersion { get; set; } = true;
    }
}
