using SchemaCompare.Desktop.Mvvm;

namespace SchemaCompare.Desktop.Settings
{
    /// <summary>One swatch in the picker. The WPF layer turns Hex into a brush.</summary>
    public sealed class AccentChoice : ObservableObject
    {
        private bool _isSelected;

        public AccentChoice(AccentOption option)
        {
            Option = option;
        }

        public AccentOption Option { get; private set; }

        public string Hex
        {
            get { return Option.Hex; }
        }

        public string Name
        {
            get { return Option.Name; }
        }

        public bool IsSelected
        {
            get { return _isSelected; }
            set { SetProperty(ref _isSelected, value); }
        }
    }
}
