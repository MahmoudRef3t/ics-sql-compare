using System.Globalization;

namespace SchemaCompare.Core.Model
{
    /// <summary>
    /// Turns the raw sys.columns numbers (max_length, precision, scale) back into the type text
    /// a developer writes by hand, so diffs and scripts read like real T-SQL.
    /// </summary>
    public static class SqlTypeFormatter
    {
        public static string Format(string typeName, int maxLength, int precision, int scale)
        {
            string type = (typeName ?? string.Empty).Trim().ToLowerInvariant();
            switch (type)
            {
                case "nvarchar":
                case "nchar":
                    return type + "(" + (maxLength < 0 ? "max" : (maxLength / 2).ToString(CultureInfo.InvariantCulture)) + ")";
                case "varchar":
                case "char":
                case "varbinary":
                case "binary":
                    return type + "(" + (maxLength < 0 ? "max" : maxLength.ToString(CultureInfo.InvariantCulture)) + ")";
                case "decimal":
                case "numeric":
                    return type + "(" + precision.ToString(CultureInfo.InvariantCulture) + "," + scale.ToString(CultureInfo.InvariantCulture) + ")";
                case "datetime2":
                case "datetimeoffset":
                case "time":
                    return type + "(" + scale.ToString(CultureInfo.InvariantCulture) + ")";
                default:
                    return type;
            }
        }
    }
}
