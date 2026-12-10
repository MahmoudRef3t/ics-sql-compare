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
