using System;
using System.Collections.Generic;
using System.Globalization;

namespace SchemaCompare.Core.Sql
{
    /// <summary>Tolerant readers for the values ADO.NET hands back from sys.* catalog views.</summary>
    public static class SqlRowExtensions
    {
        public static object GetValueOrNull(this IDictionary<string, object> row, string column)
        {
            object value;
            if (row.TryGetValue(column, out value))
            {
                return value;
            }

            return null;
        }

        public static string GetString(this IDictionary<string, object> row, string column)
        {
            object value = row.GetValueOrNull(column);
            if (value == null || value == DBNull.Value)
            {
                return null;
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        public static int GetInt32(this IDictionary<string, object> row, string column, int fallback = 0)
        {
            object value = row.GetValueOrNull(column);
            if (value == null || value == DBNull.Value)
            {
                return fallback;
            }

            try
            {
                return Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return fallback;
            }
        }

        public static long GetInt64(this IDictionary<string, object> row, string column, long fallback = 0)
        {
            object value = row.GetValueOrNull(column);
            if (value == null || value == DBNull.Value)
            {
                return fallback;
            }

            try
            {
                return Convert.ToInt64(value, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return fallback;
            }
        }

        /// <summary>sys.* exposes bit columns as bool, but some providers return 0/1 or "0"/"1".</summary>
        public static bool GetBoolean(this IDictionary<string, object> row, string column)
        {
            object value = row.GetValueOrNull(column);
            if (value == null || value == DBNull.Value)
            {
                return false;
            }

            if (value is bool)
            {
                return (bool)value;
            }

            string text = Convert.ToString(value, CultureInfo.InvariantCulture);
            return text == "1" || string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
        }
    }
}
