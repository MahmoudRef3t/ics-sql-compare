using SchemaCompare.Core.Data;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>One table in the data comparison list.</summary>
    public sealed class DataTableItemViewModel
    {
        public DataTableItemViewModel(TableDataResult result)
        {
            Model = result;
            if (result.IsSkipped)
            {
                Glyph = "!";
                Summary = result.SkipReason;
            }
            else
            {
                Glyph = result.ChangeCount > 0 ? "+" : "=";
                Summary = Describe(result);
            }
        }

        public TableDataResult Model { get; private set; }

        public string FullName
        {
            get { return Model.FullName; }
        }

        public string Glyph { get; private set; }

        public string Summary { get; private set; }

        public int ChangeCount
        {
            get { return Model.ChangeCount; }
        }

        public bool IsSkipped
        {
            get { return Model.IsSkipped; }
        }

        /// <summary>True when a unique index stood in for the missing primary key.</summary>
        public bool IsFallbackKey
        {
            get { return Model.Keys != null && Model.Keys.IsFallback; }
        }

        /// <summary>The line the UI shows above the row list: which key was used, and any caveats.</summary>
        public string KeyText
        {
            get
            {
                if (Model.Keys == null)
                {
                    return "no key";
                }

                if (!Model.Keys.IsUsable)
                {
                    return Model.Keys.Reason;
                }

                string text = "matched on " + Model.Keys.KeyText;
                if (Model.Keys.IsFallback)
                {
                    text = "matched on unique index " + Model.Keys.IndexName + " (" + Model.Keys.KeyText + ") because the table has no primary key";
                }

                return text;
            }
        }

        private static string Describe(TableDataResult result)
        {
            if (result.ChangeCount == 0)
            {
                return "identical";
            }

            var parts = new System.Collections.Generic.List<string>();
            if (result.InsertCount > 0)
            {
                parts.Add(result.InsertCount + " missing");
            }

            if (result.UpdateCount > 0)
            {
                parts.Add(result.UpdateCount + " changed");
            }

            if (result.DeleteCount > 0)
            {
                parts.Add(result.DeleteCount + " extra");
            }

            string text = string.Join(" · ", parts.ToArray());
            if (result.IsTruncated)
            {
                text += " · truncated";
            }

            return text;
        }
    }
}
