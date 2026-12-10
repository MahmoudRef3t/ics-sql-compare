using System.ComponentModel;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>One row in the differences list on the left of the window.</summary>
    public sealed class DifferenceItemViewModel : INotifyPropertyChanged
    {
        private bool _isGroupCollapsed;

        public DifferenceItemViewModel(ObjectDifference difference)
        {
            Model = difference;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>True while the section this row belongs to is folded shut.</summary>
        public bool IsGroupCollapsed
        {
            get { return _isGroupCollapsed; }
            set
            {
                if (_isGroupCollapsed == value)
                {
                    return;
                }

                _isGroupCollapsed = value;
                PropertyChangedEventHandler handler = PropertyChanged;
                if (handler != null)
                {
                    handler(this, new PropertyChangedEventArgs("IsGroupCollapsed"));
                }
            }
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

        /// <summary>
        /// Where this row sorts and groups in the object list: tables first, then views,
        /// procedures, functions, indexes, sequences, synonyms, anything else last.
        /// </summary>
        public int TypeOrder
        {
            get
            {
                string label = (TypeLabel ?? string.Empty).ToLowerInvariant();
                if (label.Contains("table")) return 0;
                if (label.Contains("view")) return 1;
                if (label.Contains("procedure")) return 2;
                if (label.Contains("function")) return 3;
                if (label.Contains("index")) return 4;
                if (label.Contains("sequence")) return 5;
                if (label.Contains("synonym")) return 6;
                return 7;
            }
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
