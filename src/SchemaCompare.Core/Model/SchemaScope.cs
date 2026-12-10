using System;
using System.Collections.Generic;
using System.Text;

namespace SchemaCompare.Core.Model
{
    /// <summary>The seven groups the filter bar offers. Indexes are a part of a table, not an object of their own.</summary>
    public enum SchemaObjectCategory
    {
        Tables = 0,
        Views = 1,
        Procedures = 2,
        Functions = 3,
        Indexes = 4,
        Sequences = 5,
        Synonyms = 6
    }

    /// <summary>
    /// Which object types take part in a comparison. It is applied twice: the reader skips the
    /// queries for the types that are switched off, and the comparer only looks at what is left, so
    /// an excluded type can never reach the object list or the generated script.
    /// </summary>
    public sealed class SchemaScope
    {
        private readonly bool[] _included = { true, true, true, true, true, true, true };

        public static SchemaScope All()
        {
            return new SchemaScope();
        }

        public static SchemaScope Only(params SchemaObjectCategory[] categories)
        {
            var scope = new SchemaScope();
            for (int index = 0; index < scope._included.Length; index++)
            {
                scope._included[index] = false;
            }

            if (categories != null)
            {
                foreach (SchemaObjectCategory category in categories)
                {
                    scope[category] = true;
                }
            }

            return scope;
        }

        public bool this[SchemaObjectCategory category]
        {
            get { return _included[(int)category]; }
            set { _included[(int)category] = value; }
        }

        public bool Tables
        {
            get { return this[SchemaObjectCategory.Tables]; }
            set { this[SchemaObjectCategory.Tables] = value; }
        }

        public bool Views
        {
            get { return this[SchemaObjectCategory.Views]; }
            set { this[SchemaObjectCategory.Views] = value; }
        }

        public bool Procedures
        {
            get { return this[SchemaObjectCategory.Procedures]; }
            set { this[SchemaObjectCategory.Procedures] = value; }
        }

        public bool Functions
        {
            get { return this[SchemaObjectCategory.Functions]; }
            set { this[SchemaObjectCategory.Functions] = value; }
        }

        public bool Indexes
        {
            get { return this[SchemaObjectCategory.Indexes]; }
            set { this[SchemaObjectCategory.Indexes] = value; }
        }

        public bool Sequences
        {
            get { return this[SchemaObjectCategory.Sequences]; }
            set { this[SchemaObjectCategory.Sequences] = value; }
        }

        public bool Synonyms
        {
            get { return this[SchemaObjectCategory.Synonyms]; }
            set { this[SchemaObjectCategory.Synonyms] = value; }
        }

        public bool IsEmpty
        {
            get
            {
                foreach (bool included in _included)
                {
                    if (included)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>Columns, keys and checks are only read when tables themselves are in scope.</summary>
        public bool NeedsTableStructure
        {
            get { return Tables || Indexes; }
        }

        public bool NeedsProgrammableObjects
        {
            get { return Tables || Views || Procedures || Functions; }
        }

        /// <summary>True when this scope covers every type the other one covers.</summary>
        public bool Covers(SchemaScope other)
        {
            if (other == null)
            {
                return true;
            }

            for (int index = 0; index < _included.Length; index++)
            {
                if (other._included[index] && !_included[index])
                {
                    return false;
                }
            }

            return true;
        }

        public bool Includes(ObjectKind kind)
        {
            switch (kind)
            {
                case ObjectKind.Table:
                case ObjectKind.Trigger:
                    return Tables;
                case ObjectKind.View:
                    return Views;
                case ObjectKind.StoredProcedure:
                    return Procedures;
                case ObjectKind.ScalarFunction:
                case ObjectKind.InlineTableFunction:
                case ObjectKind.TableValuedFunction:
                    return Functions;
                case ObjectKind.Sequence:
                    return Sequences;
                case ObjectKind.Synonym:
                    return Synonyms;
                default:
                    return false;
            }
        }

        public SchemaScope Clone()
        {
            var copy = new SchemaScope();
            Array.Copy(_included, copy._included, _included.Length);
            return copy;
        }

        public static string Label(SchemaObjectCategory category)
        {
            switch (category)
            {
                case SchemaObjectCategory.Tables:
                    return "Tables";
                case SchemaObjectCategory.Views:
                    return "Views";
                case SchemaObjectCategory.Procedures:
                    return "Procedures";
                case SchemaObjectCategory.Functions:
                    return "Functions";
                case SchemaObjectCategory.Indexes:
                    return "Indexes";
                case SchemaObjectCategory.Sequences:
                    return "Sequences";
                case SchemaObjectCategory.Synonyms:
                    return "Synonyms";
                default:
                    return category.ToString();
            }
        }

        public static IList<SchemaObjectCategory> Categories()
        {
            return new[]
            {
                SchemaObjectCategory.Tables,
                SchemaObjectCategory.Views,
                SchemaObjectCategory.Procedures,
                SchemaObjectCategory.Functions,
                SchemaObjectCategory.Indexes,
                SchemaObjectCategory.Sequences,
                SchemaObjectCategory.Synonyms
            };
        }

        /// <summary>"Tables, Views and Indexes" - the line the drawer shows so the scope is never a guess.</summary>
        public string Describe()
        {
            var names = new List<string>();
            foreach (SchemaObjectCategory category in Categories())
            {
                if (this[category])
                {
                    names.Add(Label(category));
                }
            }

            if (names.Count == 0)
            {
                return "nothing";
            }

            var builder = new StringBuilder();
            for (int index = 0; index < names.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append(index == names.Count - 1 ? " and " : ", ");
                }

                builder.Append(names[index]);
            }

            return builder.ToString();
        }

        public override string ToString()
        {
            return Describe();
        }
    }
}
