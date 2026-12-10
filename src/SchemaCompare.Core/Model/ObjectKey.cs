using System;

namespace SchemaCompare.Core.Model
{
    /// <summary>Kinds of database objects this tool compares.</summary>
    public enum ObjectKind
    {
        Table = 0,
        View = 1,
        StoredProcedure = 2,
        ScalarFunction = 3,
        InlineTableFunction = 4,
        TableValuedFunction = 5,
        Trigger = 6,
        Sequence = 7,
        Synonym = 8
    }

    /// <summary>
    /// Identity of a schema object: kind + schema + name. Comparison is case insensitive
    /// because SQL Server identifiers usually are, and the key is used as a dictionary key.
    /// </summary>
    public readonly struct ObjectKey : IEquatable<ObjectKey>
    {
        public ObjectKey(ObjectKind kind, string schema, string name)
        {
            Kind = kind;
            Schema = schema ?? string.Empty;
            Name = name ?? string.Empty;
        }

        public ObjectKind Kind { get; }

        public string Schema { get; }

        public string Name { get; }

        public string FullName
        {
            get { return Schema.Length == 0 ? Name : Schema + "." + Name; }
        }

        public bool Equals(ObjectKey other)
        {
            return Kind == other.Kind
                && string.Equals(Schema, other.Schema, StringComparison.OrdinalIgnoreCase)
                && string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object obj)
        {
            return obj is ObjectKey && Equals((ObjectKey)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)Kind;
                hash = (hash * 397) ^ StringComparer.OrdinalIgnoreCase.GetHashCode(Schema);
                hash = (hash * 397) ^ StringComparer.OrdinalIgnoreCase.GetHashCode(Name);
                return hash;
            }
        }

        public override string ToString()
        {
            return Kind + " " + FullName;
        }
    }
}
