using SchemaCompare.Core.Data;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>One changed row as the list shows it.</summary>
    public sealed class RowChangeViewModel
    {
        public RowChangeViewModel(RowChange change)
        {
            KeyText = change.KeyText;
            switch (change.Kind)
            {
                case RowChangeKind.Insert:
                    Glyph = "+";
                    Kind = "insert";
                    Detail = change.Values.Count + " column" + (change.Values.Count == 1 ? string.Empty : "s");
                    break;
                case RowChangeKind.Update:
                    Glyph = "~";
                    Kind = "update";
                    Detail = Describe(change);
                    break;
                default:
                    Glyph = "-";
                    Kind = "delete";
                    Detail = "row removed";
                    break;
            }
        }

        public string Glyph { get; private set; }

        public string Kind { get; private set; }

        public string KeyText { get; private set; }

        public string Detail { get; private set; }

        private static string Describe(RowChange change)
        {
            if (change.Values.Count == 0)
            {
                return "no visible columns differ";
            }

            string first = change.Values[0].Column;
            if (change.Values.Count == 1)
            {
                return first + " changed";
            }

            return first + " and " + (change.Values.Count - 1) + " more changed";
        }
    }
}
