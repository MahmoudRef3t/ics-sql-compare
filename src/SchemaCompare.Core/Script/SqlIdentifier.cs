namespace SchemaCompare.Core.Script
{
    /// <summary>Quoting helpers. Every identifier in generated scripts goes through here.</summary>
    public static class SqlIdentifier
    {
        public static string Quote(string name)
        {
            return "[" + (name ?? string.Empty).Replace("]", "]]") + "]";
        }

        public static string Qualify(string schema, string name)
        {
            if (string.IsNullOrEmpty(schema))
            {
                return Quote(name);
            }

            return Quote(schema) + "." + Quote(name);
        }

        public static string Literal(string value)
        {
            return "N'" + (value ?? string.Empty).Replace("'", "''") + "'";
        }
    }
}
