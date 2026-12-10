using System.Collections.Generic;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Data
{
    public enum RowChangeKind
    {
        Insert = 0,
        Update = 1,
        Delete = 2
    }

    /// <summary>One column value as it will be written into the script.</summary>
    public sealed class ColumnValue
    {
        public ColumnValue(string column, object value, string typeName)
        {
            Column = column;
            Value = value;
            TypeName = typeName;
        }

        public string Column { get; }

        public object Value { get; }

        public string TypeName { get; }

        public override string ToString()
        {
            return Column + " = " + (Value == null ? "NULL" : Value.ToString());
        }
    }

    /// <summary>A single row that differs between the two databases.</summary>
    public sealed class RowChange
    {
        public RowChange(RowChangeKind kind, ObjectKey table, IReadOnlyList<ColumnValue> keyValues)
        {
            Kind = kind;
            Table = table;
            KeyValues = keyValues ?? new List<ColumnValue>();
            Values = new List<ColumnValue>();
        }

        public RowChangeKind Kind { get; }

        public ObjectKey Table { get; }

        /// <summary>The key columns and their values, used in the WHERE clause.</summary>
        public IReadOnlyList<ColumnValue> KeyValues { get; }

        /// <summary>For an insert: every scripted column. For an update: only the columns that differ.</summary>
        public List<ColumnValue> Values { get; }

        /// <summary>Readable key, e.g. "CUST_NO=1001".</summary>
        public string KeyText
        {
            get
            {
                var parts = new List<string>();
                foreach (ColumnValue value in KeyValues)
                {
                    parts.Add(value.Column + "=" + FormatKeyPart(value.Value));
                }

                return string.Join(", ", parts.ToArray());
            }
        }

        private static string FormatKeyPart(object value)
        {
            if (value == null || value == System.DBNull.Value)
            {
                return "NULL";
            }

            return System.Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
