using System;
using SchemaCompare.Core.Model;
using SchemaCompare.Desktop.Mvvm;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>
    /// One pill in the filter bar. The switch writes straight into the comparison scope, and the
    /// count is how many changed objects of this type the last comparison found.
    /// </summary>
    public sealed class ObjectTypeFilterViewModel : ObservableObject
    {
        private readonly SchemaScope _scope;
        private readonly Action<ObjectTypeFilterViewModel> _changed;
        private int _count;
        private bool _isAvailable = true;
        private string _unavailableReason;

        public ObjectTypeFilterViewModel(SchemaObjectCategory category, SchemaScope scope, Action<ObjectTypeFilterViewModel> changed)
        {
            Category = category;
            _scope = scope;
            _changed = changed;
        }

        public SchemaObjectCategory Category { get; private set; }

        public string Label
        {
            get { return SchemaScope.Label(Category); }
        }

        public bool IsIncluded
        {
            get { return _scope[Category]; }
            set
            {
                if (_scope[Category] == value)
                {
                    return;
                }

                _scope[Category] = value;
                OnPropertyChanged("IsIncluded");
                if (_changed != null)
                {
                    _changed(this);
                }
            }
        }

        /// <summary>False when the server could not answer for this type; the pill greys out.</summary>
        public bool IsAvailable
        {
            get { return _isAvailable; }
        }

        public string UnavailableReason
        {
            get { return _unavailableReason; }
        }

        public string ToolTipText
        {
            get
            {
                return _isAvailable
                    ? "Tick to include this object type in the comparison and the script"
                    : "Not available on this server: " + _unavailableReason;
            }
        }

        /// <summary>
        /// Called after a read the server refused part of. It writes the scope directly instead of
        /// going through IsIncluded, so the screen does not start a second comparison by itself.
        /// </summary>
        public void MarkUnavailable(string reason)
        {
            _scope[Category] = false;
            _isAvailable = false;
            _unavailableReason = reason;
            _count = 0;
            OnPropertyChanged("IsIncluded");
            OnPropertyChanged("IsAvailable");
            OnPropertyChanged("UnavailableReason");
            OnPropertyChanged("ToolTipText");
            OnPropertyChanged("Count");
            OnPropertyChanged("HasCount");
            OnPropertyChanged("CountText");
        }

        public void MarkAvailable()
        {
            if (_isAvailable && _unavailableReason == null)
            {
                return;
            }

            _isAvailable = true;
            _unavailableReason = null;
            OnPropertyChanged("IsAvailable");
            OnPropertyChanged("UnavailableReason");
            OnPropertyChanged("ToolTipText");
        }

        public int Count
        {
            get { return _count; }
            set
            {
                if (SetProperty(ref _count, value))
                {
                    OnPropertyChanged("HasCount");
                    OnPropertyChanged("CountText");
                }
            }
        }

        public bool HasCount
        {
            get { return _count > 0; }
        }

        public string CountText
        {
            get { return _count.ToString(); }
        }
    }
}
