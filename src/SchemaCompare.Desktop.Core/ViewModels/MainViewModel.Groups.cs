using System.Collections.Generic;
using System.Collections.ObjectModel;
using SchemaCompare.Desktop.Mvvm;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>
    /// The object list is grouped into one section per object type. A section can be folded shut,
    /// and the fold survives a re-compare and a filter change, so the list does not jump back open
    /// under the user's hands.
    /// </summary>
    public sealed partial class MainViewModel
    {
        private readonly List<string> _collapsedGroups = new List<string>();

        /// <summary>The section names that are folded shut right now.</summary>
        public ObservableCollection<string> CollapsedGroups { get; private set; }

        public RelayCommand<string> ToggleGroupCommand { get; private set; }

        /// <summary>Folds a section shut, or opens it again. Null or empty is ignored.</summary>
        public void ToggleGroup(string group)
        {
            if (string.IsNullOrEmpty(group))
            {
                return;
            }

            if (_collapsedGroups.Contains(group))
            {
                _collapsedGroups.Remove(group);
            }
            else
            {
                _collapsedGroups.Add(group);
            }

            ApplyGroupCollapse();
        }

        public bool IsGroupCollapsed(string group)
        {
            return !string.IsNullOrEmpty(group) && _collapsedGroups.Contains(group);
        }

        private void InitializeGroups()
        {
            CollapsedGroups = new ObservableCollection<string>();
            ToggleGroupCommand = new RelayCommand<string>(ToggleGroup);
        }

        /// <summary>Pushes the fold state onto the rows, and tells the headers to redraw.</summary>
        private void ApplyGroupCollapse()
        {
            if (Differences == null)
            {
                return;
            }

            foreach (DifferenceItemViewModel item in Differences)
            {
                item.IsGroupCollapsed = IsGroupCollapsed(item.TypeLabel);
            }

            if (CollapsedGroups == null)
            {
                return;
            }

            CollapsedGroups.Clear();
            foreach (string name in _collapsedGroups)
            {
                CollapsedGroups.Add(name);
            }

            OnPropertyChanged("CollapsedGroups");
        }
    }
}
