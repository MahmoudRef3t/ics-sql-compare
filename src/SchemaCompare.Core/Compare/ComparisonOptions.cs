using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Compare
{
    /// <summary>Toggles that decide what counts as a difference.</summary>
    public sealed class ComparisonOptions
    {
        /// <summary>Which object types are compared at all; anything outside it is invisible here.</summary>
        public SchemaScope Scope { get; set; } = SchemaScope.All();

        /// <summary>Collapse runs of whitespace and drop blank lines before comparing definitions.</summary>
        public bool IgnoreWhitespace { get; set; } = true;

        /// <summary>Compare object definitions case insensitively.</summary>
        public bool IgnoreCaseInDefinitions { get; set; } = true;

        /// <summary>Column order is reported as a note only, never as a scripted change.</summary>
        public bool IgnoreColumnOrder { get; set; } = true;

        public bool IgnoreCollation { get; set; } = true;

        public bool CompareIndexes { get; set; } = true;


        public bool CompareForeignKeys { get; set; } = true;

        public bool CompareCheckConstraints { get; set; } = true;

        public bool CompareDefaults { get; set; } = true;

        /// <summary>Keep identical objects in the result so the UI can show them when asked.</summary>
        public bool IncludeIdentical { get; set; }
    }
}
