using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>One row in the differences list on the left of the window.</summary>
    public sealed class DifferenceItemViewModel
    {
        public DifferenceItemViewModel(ObjectDifference difference)
        {
            Model = difference;
        }

        public ObjectDifference Model { get; private set; }

        public ObjectKey Key
        {
            get { return Model.Key; }
        }

        public string FullName
        {
            get { return Model.Key.FullName; }
        }

        public string TypeLabel
        {
            get { return Model.ObjectTypeLabel; }
        }

        public string Summary
        {
            get { return Model.Summary; }
        }

        public DifferenceKind Kind
        {
            get { return Model.Kind; }
        }

        /// <summary>The little status square: changed, added, removed or identical.</summary>
        public string Glyph
        {
            get
            {
                switch (Model.Kind)
                {
                    case DifferenceKind.SourceOnly:
                        return "+";
                    case DifferenceKind.TargetOnly:
                        return "\u2212";
                    case DifferenceKind.Modified:
                        return "\u2260";
                    default:
                        return "=";
                }
            }
        }

        public int ChangeCount
        {
            get { return Model.ChangeCount; }
        }
    }
}
