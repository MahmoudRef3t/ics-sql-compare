using System;
using System.Globalization;
using System.Text;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Data
{
    /// <summary>
    /// Turns a value read from a database back into T-SQL that produces the same value: unicode
    /// strings get an N prefix, binary becomes 0x..., dates and GUIDs are wrapped in CAST so the
    /// script does not depend on the session's language or date format.
    /// </summary>
    public static class SqlValueLiteral
    {
        public static bool TryFormat(object value, ColumnSchema column, int maxBytes, out string literal, out string reason)
        {
            literal = null;
            reason = null;

            if (RowValueComparer.IsNull(value))
            {
                literal = "NULL";
                return true;
            }

            string type = column == null || column.TypeName == null
                ? string.Empty
                : column.TypeName.Trim().ToLowerInvariant();
            var bytes = value as byte[];
            if (bytes != null)
            {
                if (bytes.Length > maxBytes)
                {
                    reason = "the binary value is larger than " + maxBytes + " bytes";
                    return false;
                }

                var hex = new StringBuilder(2 + bytes.Length * 2);
                hex.Append("0x");
                foreach (byte item in bytes)
                {
                    hex.Append(item.ToString("X2", CultureInfo.InvariantCulture));
                }

                literal = hex.ToString();
                return true;
            }

            string text = value as string;
            if (text != null)
            {
                if (text.Length > maxBytes)
                {
                    reason = "the text value is longer than " + maxBytes + " characters";
                    return false;
                }

                if (text.IndexOf('\0') >= 0)
                {
                    reason = "the text contains a null character";
                    return false;
                }

                literal = StringLiteral(text, IsUnicodeType(type));
                return true;
            }

            switch (type)
            {
                case "bit":
                    literal = Convert.ToBoolean(value, CultureInfo.InvariantCulture) ? "1" : "0";
                    return true;

                case "tinyint":
                case "smallint":
                case "int":
                case "bigint":
                    literal = Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                    return true;

                case "decimal":
                case "numeric":
                case "money":
                case "smallmoney":
                    literal = Convert.ToDecimal(value, CultureInfo.InvariantCulture)
                        .ToString("0.#############################", CultureInfo.InvariantCulture);
                    return true;

                case "float":
                    literal = "CAST(" + Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture) + " AS float)";
                    return true;

                case "real":
                    literal = "CAST(" + Convert.ToSingle(value, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture) + " AS real)";
                    return true;

                case "date":
                    literal = "CAST('" + ToDateTime(value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "' AS date)";
                    return true;

                case "datetime":
                    literal = "CAST('" + ToDateTime(value).ToString("yyyy-MM-dd'T'HH:mm:ss.fff", CultureInfo.InvariantCulture) + "' AS datetime)";
                    return true;

                case "smalldatetime":
                    literal = "CAST('" + ToDateTime(value).ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture) + "' AS smalldatetime)";
                    return true;

                case "datetime2":
                    literal = "CAST('" + ToDateTime(value).ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff", CultureInfo.InvariantCulture) + "' AS datetime2)";
                    return true;

                case "time":
                    literal = "CAST('" + ToTime(value).ToString("hh\\:mm\\:ss\\.fffffff", CultureInfo.InvariantCulture) + "' AS time)";
                    return true;

                case "datetimeoffset":
                    literal = "CAST('" + ToDateTimeOffset(value).ToString("yyyy-MM-dd'T'HH:mm:ss.fffffffzzz", CultureInfo.InvariantCulture) + "' AS datetimeoffset)";
                    return true;

                case "uniqueidentifier":
                    literal = "CAST('" + ((Guid)value).ToString("D") + "' AS uniqueidentifier)";
                    return true;

                case "xml":
                    literal = "N'" + text.Replace("'", "''") + "'";
                    return true;
            }

            // Unknown column type (or a column we do not have metadata for): script what the value
            // obviously is, and refuse anything that could be written wrong.
            if (RowValueComparer.IsNumeric(value))
            {
                literal = Convert.ToDecimal(value, CultureInfo.InvariantCulture).ToString("0.#############################", CultureInfo.InvariantCulture);
                return true;
            }

            if (value is DateTime)
            {
                literal = "CAST('" + ((DateTime)value).ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff", CultureInfo.InvariantCulture) + "' AS datetime2)";
                return true;
            }

            if (value is Guid)
            {
                literal = "CAST('" + ((Guid)value).ToString("D") + "' AS uniqueidentifier)";
                return true;
            }

            if (value is bool)
            {
                literal = (bool)value ? "1" : "0";
                return true;
            }

            reason = "the type " + (string.IsNullOrEmpty(type) ? value.GetType().Name : type) + " is not scripted";
            return false;
        }

        public static string StringLiteral(string value, bool unicode)
        {
            return (unicode ? "N'" : "'") + (value ?? string.Empty).Replace("'", "''") + "'";
        }

        public static bool IsUnicodeType(string type)
        {
            switch (type)
            {
                case "nchar":
                case "nvarchar":
                case "ntext":
                case "sysname":
                case "xml":
                    return true;
                default:
                    return false;
            }
        }

        private static DateTime ToDateTime(object value)
        {
            if (value is DateTime)
            {
                return (DateTime)value;
            }

            if (value is DateTimeOffset)
            {
                return ((DateTimeOffset)value).DateTime;
            }

            return Convert.ToDateTime(value, CultureInfo.InvariantCulture);
        }

        private static DateTimeOffset ToDateTimeOffset(object value)
        {
            if (value is DateTimeOffset)
            {
                return (DateTimeOffset)value;
            }

            return new DateTimeOffset(ToDateTime(value));
        }

        private static TimeSpan ToTime(object value)
        {
            if (value is TimeSpan)
            {
                return (TimeSpan)value;
            }

            if (value is DateTime)
            {
                return ((DateTime)value).TimeOfDay;
            }

            return (TimeSpan)Convert.ChangeType(value, typeof(TimeSpan), CultureInfo.InvariantCulture);
        }
    }
}
