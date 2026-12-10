using System;
using SchemaCompare.Core.Script;
using SchemaCompare.Desktop.Mvvm;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>A single generated statement with its own tick box.</summary>
    public sealed class ScriptItemViewModel : ObservableObject
    {
        private bool _isSelected;

        public ScriptItemViewModel(ScriptStatement statement)
        {
            Statement = statement;
            _isSelected = statement.IsSelected;
        }

        public ScriptStatement Statement { get; private set; }

        public int Order
        {
            get { return Statement.Order; }
        }

        public string Description
        {
            get { return Statement.Description; }
        }

        public string Sql
        {
            get { return Statement.Sql; }
        }

        public bool IsDestructive
        {
            get { return Statement.IsDestructive; }
        }

        public bool IsManual
        {
            get { return Statement.IsManual; }
        }

        public string Phase
        {
            get { return Statement.Phase.ToString(); }
        }

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (SetProperty(ref _isSelected, value))
                {
                    Statement.IsSelected = value;
                    EventHandler handler = SelectionChanged;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                }
            }
        }

        public event EventHandler SelectionChanged;
    }
}
