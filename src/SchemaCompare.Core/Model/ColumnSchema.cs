namespace SchemaCompare.Core.Model
{
    /// <summary>One column of a table or view, as read from sys.columns.</summary>
    public sealed class ColumnSchema
    {
        public string Name { get; set; }

        public int Ordinal { get; set; }

        public string TypeName { get; set; }

        /// <summary>sys.columns.max_length; -1 means (max).</summary>
        public int MaxLength { get; set; }

        public int Precision { get; set; }

        public int Scale { get; set; }

        public bool IsNullable { get; set; }

        public bool IsIdentity { get; set; }

        public bool IsComputed { get; set; }

        public string ComputedDefinition { get; set; }

        public string DefaultConstraintName { get; set; }

        public string DefaultDefinition { get; set; }

        public string CollationName { get; set; }

        /// <summary>Type text as a developer writes it, e.g. nvarchar(150) or decimal(18,2).</summary>
        public string TypeDisplay
        {
            get { return SqlTypeFormatter.Format(TypeName, MaxLength, Precision, Scale); }
        }

        public bool HasDefault
        {
            get { return !string.IsNullOrWhiteSpace(DefaultDefinition); }
        }
    }
}
