using System.Collections.Generic;

namespace SchemaCompare.Core.Model
{
    /// <summary>
    /// A view, procedure, function or trigger. The body is kept as raw definition text and
    /// compared after normalization, the same way SQL Delta shows "definition differs".
    /// </summary>
    public sealed class ProgrammableObjectSchema
    {
        public string Schema { get; set; }

        public string Name { get; set; }

        public ObjectKind Kind { get; set; }

        public string Definition { get; set; }

        /// <summary>For triggers: the table the trigger is attached to, schema-qualified.</summary>
        public string ParentTable { get; set; }

        /// <summary>Schema-qualified names of other programmable objects this one references.</summary>
        public List<string> Dependencies { get; set; } = new List<string>();

        public ObjectKey Key
        {
            get { return new ObjectKey(Kind, Schema, Name); }
        }

        public string FullName
        {
            get { return string.IsNullOrEmpty(Schema) ? Name : Schema + "." + Name; }
        }
    }
}
