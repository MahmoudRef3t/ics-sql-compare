namespace SchemaCompare.Core.Script
{
    public sealed class SyncScriptOptions
    {
        /// <summary>
        /// CREATE OR ALTER needs SQL Server 2016 SP1 or newer. Set from the target's product
        /// version, or override it for an older server.
        /// </summary>
        public bool UseCreateOrAlter { get; set; } = true;

        public bool IncludeGoBatches { get; set; } = true;

        /// <summary>When false, DROP statements are listed as comments instead of being scripted.</summary>
        public bool AllowDestructiveStatements { get; set; } = true;

        public bool WrapInTransaction { get; set; } = true;

        public string HeaderComment { get; set; }

        /// <summary>Reads the major version out of something like 15.0.2000.5 (15 = SQL Server 2019).</summary>
        public static SyncScriptOptions ForTargetVersion(string productVersion)
        {
            var options = new SyncScriptOptions();
            if (!string.IsNullOrEmpty(productVersion))
            {
                string majorText = productVersion.Split('.')[0];
                int major;
                if (int.TryParse(majorText, out major))
                {
                    options.UseCreateOrAlter = major >= 13;
                }
            }

            return options;
        }
    }
}
