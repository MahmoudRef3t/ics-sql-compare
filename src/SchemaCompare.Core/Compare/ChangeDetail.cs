namespace SchemaCompare.Core.Compare
{
    public enum ChangeType
    {
        Add = 0,
        Remove = 1,
        Modify = 2
    }

    public enum ChangeScope
    {
        Object = 0,
        Column = 1,
        Index = 2,
        ForeignKey = 3,
        CheckConstraint = 4,
        Definition = 5,
        Sequence = 6,
        Synonym = 7
    }

    /// <summary>
    /// One concrete difference inside an object: a column added, a type widened, an index dropped.
    /// The script generator works from these, so they carry the property names it switches on.
    /// </summary>
    public sealed class ChangeDetail
    {
        public ChangeType Type { get; set; }

        public ChangeScope Scope { get; set; }

        /// <summary>Column, index, constraint or object name this change belongs to.</summary>
        public string Name { get; set; }

        /// <summary>Property name such as Type, Nullability, Default, Definition, KeyColumns.</summary>
        public string Property { get; set; }

        public string SourceValue { get; set; }

        public string TargetValue { get; set; }

        /// <summary>True when the tool cannot script this safely and a human has to decide.</summary>
        public bool RequiresManualIntervention { get; set; }

        public string Note { get; set; }

        public override string ToString()
        {
            string label = Scope + " " + Name;
            if (!string.IsNullOrEmpty(Property))
            {
                label += " (" + Property + ")";
            }

            return Type + ": " + label;
        }
    }
}
