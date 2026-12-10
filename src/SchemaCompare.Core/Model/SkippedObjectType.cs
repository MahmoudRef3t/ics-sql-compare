namespace SchemaCompare.Core.Model
{
    /// <summary>One object type the server could not answer for, and why.</summary>
    public sealed class SkippedObjectType
    {
        public SkippedObjectType()
        {
        }

        public SkippedObjectType(SchemaObjectCategory category, string reason)
        {
            Category = category;
            Reason = reason;
        }

        public SchemaObjectCategory Category { get; set; }

        /// <summary>The server's own words, trimmed to one line.</summary>
        public string Reason { get; set; }
    }
}
