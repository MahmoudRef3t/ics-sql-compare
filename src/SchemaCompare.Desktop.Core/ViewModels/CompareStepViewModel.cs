using SchemaCompare.Desktop.Mvvm;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>Where one line of the progress list stands.</summary>
    public enum CompareStepState
    {
        Pending,
        Current,
        Done
    }

    /// <summary>
    /// One step of a comparison. The steps are decided before the first query runs, so the
    /// percentage is a count of finished steps, not a guess.
    /// </summary>
    public sealed class CompareStepViewModel : ObservableObject
    {
        private CompareStepState _state = CompareStepState.Pending;

        public CompareStepViewModel(string side, string label)
        {
            Side = side;
            Label = label;
        }

        /// <summary>"Source", "Target", or empty for the steps that are not a database read.</summary>
        public string Side { get; private set; }

        public string Label { get; private set; }

        public string SideLabel
        {
            get { return string.IsNullOrEmpty(Side) ? "Both" : Side; }
        }

        public CompareStepState State
        {
            get { return _state; }
            set
            {
                if (_state == value)
                {
                    return;
                }

                _state = value;
                OnPropertyChanged("State");
                OnPropertyChanged("IsDone");
                OnPropertyChanged("IsCurrent");
                OnPropertyChanged("IsPending");
            }
        }

        public bool IsDone
        {
            get { return _state == CompareStepState.Done; }
        }

        public bool IsCurrent
        {
            get { return _state == CompareStepState.Current; }
        }

        public bool IsPending
        {
            get { return _state == CompareStepState.Pending; }
        }
    }
}
