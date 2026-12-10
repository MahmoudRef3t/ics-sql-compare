using SchemaCompare.Core.Compare;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>One property-level change shown for the selected object.</summary>
    public sealed class ChangeRowViewModel
    {
        public static ChangeRowViewModel FromDetail(ChangeDetail detail)
        {
            return new ChangeRowViewModel
            {
                Glyph = detail.Type == ChangeType.Add ? "+" : detail.Type == ChangeType.Remove ? "\u2212" : "\u2260",
                Type = detail.Type,
                Scope = detail.Scope.ToString(),
                Name = detail.Name,
                Property = detail.Property,
                SourceValue = detail.SourceValue,
                TargetValue = detail.TargetValue,
                Action = ActionFor(detail),
                IsManual = detail.RequiresManualIntervention
            };
        }

        public string Glyph { get; set; }

        public ChangeType Type { get; set; }

        public string Scope { get; set; }

        public string Name { get; set; }

        public string Property { get; set; }

        public string SourceValue { get; set; }

        public string TargetValue { get; set; }

        public string Action { get; set; }

        public bool IsManual { get; set; }

        private static string ActionFor(ChangeDetail detail)
        {
            if (detail.RequiresManualIntervention)
            {
                return "MANUAL";
            }

            if (detail.Type == ChangeType.Add)
            {
                return detail.Scope == ChangeScope.Column ? "ADD" : "CREATE";
            }

            if (detail.Type == ChangeType.Remove)
            {
                return detail.Scope == ChangeScope.Column ? "DROP" : "DROP";
            }

            return "ALTER";
        }
    }
}
