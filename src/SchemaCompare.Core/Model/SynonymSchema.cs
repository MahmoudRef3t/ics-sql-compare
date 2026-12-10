namespace SchemaCompare.Core.Model
{
    public sealed class SynonymSchema
    {
        public string Schema { get; set; }

        public string Name { get; set; }

        public string BaseObjectName { get; set; }

        public ObjectKey Key
        {
            get { return new ObjectKey(ObjectKind.Synonym, Schema, Name); }
        }
    }
}
