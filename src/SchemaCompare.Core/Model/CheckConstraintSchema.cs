namespace SchemaCompare.Core.Model
{
    public sealed class CheckConstraintSchema
    {
        public string Name { get; set; }

        public string TableSchema { get; set; }

        public string TableName { get; set; }

        public string Definition { get; set; }

        public bool IsNotTrusted { get; set; }

        public bool IsDisabled { get; set; }
    }
}
