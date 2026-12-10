namespace SchemaCompare.Core.Model
{
    public sealed class SequenceSchema
    {
        public string Schema { get; set; }

        public string Name { get; set; }

        public string DataType { get; set; }

        public long StartValue { get; set; }

        public long Increment { get; set; }

        public ObjectKey Key
        {
            get { return new ObjectKey(ObjectKind.Sequence, Schema, Name); }
        }

        public string Signature
        {
            get { return (DataType ?? "bigint") + " start " + StartValue + " increment " + Increment; }
        }
    }
}
