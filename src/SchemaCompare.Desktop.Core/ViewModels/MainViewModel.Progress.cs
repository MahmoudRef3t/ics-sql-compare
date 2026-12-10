using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using SchemaCompare.Core.Model;
using SchemaCompare.Desktop.Mvvm;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>
    /// The progress card shown while a comparison runs, the per-side database pickers, and the
    /// "these numbers are from before you changed a database" flag on the Compare button.
    /// </summary>
    public sealed partial class MainViewModel
    {
        private readonly ObservableCollection<CompareStepViewModel> _compareSteps =
            new ObservableCollection<CompareStepViewModel>();

        private SynchronizationContext _progressContext;
        private bool _isComparing;
        private int _progressPercent;
        private string _progressMessage = string.Empty;
        private bool _isCompareStale;
        private bool _isLoadingSourceDatabases;
        private bool _isLoadingTargetDatabases;
        private string _sourceDatabaseMessage = string.Empty;
        private string _targetDatabaseMessage = string.Empty;

        /// <summary>Called once from the constructor.</summary>
        private void InitializeProgress()
        {
            CompareSteps = _compareSteps;
            SourceDatabases = new ObservableCollection<string>();
            TargetDatabases = new ObservableCollection<string>();
            LoadSourceDatabasesCommand = new AsyncRelayCommand(() => LoadDatabasesAsync(true));
            LoadTargetDatabasesCommand = new AsyncRelayCommand(() => LoadDatabasesAsync(false));
        }

        public ObservableCollection<CompareStepViewModel> CompareSteps { get; private set; }

        public ObservableCollection<string> SourceDatabases { get; private set; }

        public ObservableCollection<string> TargetDatabases { get; private set; }

        public AsyncRelayCommand LoadSourceDatabasesCommand { get; private set; }

        public AsyncRelayCommand LoadTargetDatabasesCommand { get; private set; }

        public bool IsComparing
        {
            get { return _isComparing; }
            private set { SetProperty(ref _isComparing, value); }
        }

        /// <summary>Finished steps over planned steps. It never goes backwards.</summary>
        public int ProgressPercent
        {
            get { return _progressPercent; }
            private set
            {
                if (SetProperty(ref _progressPercent, value))
                {
                    OnPropertyChanged("ProgressPercentText");
                }
            }
        }

        public string ProgressPercentText
        {
            get { return _progressPercent + "%"; }
        }

        public string ProgressMessage
        {
            get { return _progressMessage; }
            private set { SetProperty(ref _progressMessage, value); }
        }

        public string ProgressTitle
        {
            get
            {
                string source = Source == null || string.IsNullOrEmpty(Source.Database) ? "source" : Source.Database;
                string target = Target == null || string.IsNullOrEmpty(Target.Database) ? "target" : Target.Database;
                return source + "  \u2192  " + target;
            }
        }

        /// <summary>True when a database or server changed after the last successful comparison.</summary>
        public bool IsCompareStale
        {
            get { return _isCompareStale; }
            private set
            {
                if (SetProperty(ref _isCompareStale, value))
                {
                    OnPropertyChanged("CompareButtonText");
                }
            }
        }

        public string CompareButtonText
        {
            get { return _isCompareStale && _result != null ? "Compare again" : "Compare"; }
        }

        public bool IsLoadingSourceDatabases
        {
            get { return _isLoadingSourceDatabases; }
            private set
            {
                if (SetProperty(ref _isLoadingSourceDatabases, value))
                {
                    OnPropertyChanged("HasSourceDatabaseMessage");
                }
            }
        }

        public bool IsLoadingTargetDatabases
        {
            get { return _isLoadingTargetDatabases; }
            private set
            {
                if (SetProperty(ref _isLoadingTargetDatabases, value))
                {
                    OnPropertyChanged("HasTargetDatabaseMessage");
                }
            }
        }

        public string SourceDatabaseMessage
        {
            get { return _sourceDatabaseMessage; }
            private set
            {
                if (SetProperty(ref _sourceDatabaseMessage, value))
                {
                    OnPropertyChanged("HasSourceDatabaseMessage");
                }
            }
        }

        public string TargetDatabaseMessage
        {
            get { return _targetDatabaseMessage; }
            private set
            {
                if (SetProperty(ref _targetDatabaseMessage, value))
                {
                    OnPropertyChanged("HasTargetDatabaseMessage");
                }
            }
        }

        /// <summary>Set by the picker's list; picking a name switches that side and reloads.</summary>
        public string SourceDatabaseChoice
        {
            get { return Source == null ? null : Source.Database; }
            set
            {
                PickDatabase(true, value);
                OnPropertyChanged("SourceDatabaseChoice");
            }
        }

        public string TargetDatabaseChoice
        {
            get { return Target == null ? null : Target.Database; }
            set
            {
                PickDatabase(false, value);
                OnPropertyChanged("TargetDatabaseChoice");
            }
        }

        /// <summary>"7 of 13 steps" under the bar, so the number is explainable.</summary>
        public string ProgressStepsText
        {
            get
            {
                int done = 0;
                foreach (CompareStepViewModel step in _compareSteps)
                {
                    if (step.State == CompareStepState.Done)
                    {
                        done++;
                    }
                }

                return done + " of " + _compareSteps.Count + " steps";
            }
        }

        public bool HasSourceDatabaseMessage
        {
            get { return !string.IsNullOrEmpty(_sourceDatabaseMessage); }
        }

        public bool HasTargetDatabaseMessage
        {
            get { return !string.IsNullOrEmpty(_targetDatabaseMessage); }
        }

        /// <summary>
        /// The read phases this scope will actually run, in the order the reader runs them. The
        /// reader reports the same names, so a step it skips is simply never marked done.
        /// </summary>
        private static List<string> PlannedPhases(SchemaScope scope)
        {
            var phases = new List<string>();
            if (scope.NeedsTableStructure)
            {
                phases.Add("tables");
                phases.Add("indexes");
                phases.Add("keys");
            }

            if (scope.NeedsProgrammableObjects)
            {
                phases.Add("programmable");
            }

            if (scope.Includes(ObjectKind.Sequence))
            {
                phases.Add("sequences");
            }

            if (scope.Includes(ObjectKind.Synonym))
            {
                phases.Add("synonyms");
            }

            return phases;
        }

        private static string PhaseLabel(string phase)
        {
            switch (phase)
            {
                case "tables": return "Tables and columns";
                case "indexes": return "Indexes";
                case "keys": return "Keys and constraints";
                case "programmable": return "Views, procedures and functions";
                case "sequences": return "Sequences";
                case "synonyms": return "Synonyms";
                default: return phase;
            }
        }

        private void BeginProgress(SchemaScope scope)
        {
            _progressContext = SynchronizationContext.Current;
            _compareSteps.Clear();
            foreach (string phase in PlannedPhases(scope))
            {
                _compareSteps.Add(new CompareStepViewModel("Source", PhaseLabel(phase)));
                _compareSteps.Add(new CompareStepViewModel("Target", PhaseLabel(phase)));
            }

            _compareSteps.Add(new CompareStepViewModel(string.Empty, "Compare and build the script"));
            ProgressPercent = 0;
            ProgressMessage = "Starting…";
            IsComparing = true;
            MarkFirstStepCurrent();
            OnPropertyChanged("ProgressTitle");
        }

        private void EndProgress()
        {
            IsComparing = false;
            _progressContext = null;
        }

        private void MarkFirstStepCurrent()
        {
            if (_compareSteps.Count > 0)
            {
                _compareSteps[0].State = CompareStepState.Current;
            }
        }

        /// <summary>Called from the background read thread, so it hops back to the UI thread.</summary>
        private void ReportPhase(int sideIndex, string phase)
        {
            SynchronizationContext context = _progressContext;
            if (context == null)
            {
                ApplyPhaseReport(sideIndex, phase);
                return;
            }

            context.Post(state => ApplyPhaseReport(sideIndex, phase), null);
        }

        private void ApplyPhaseReport(int sideIndex, string phase)
        {
            string side = sideIndex == 0 ? "Source" : "Target";
            string label = PhaseLabel(phase);
            CompareStepViewModel step = null;
            foreach (CompareStepViewModel candidate in _compareSteps)
            {
                if (candidate.Side == side && candidate.Label == label && candidate.State != CompareStepState.Done)
                {
                    step = candidate;
                    break;
                }
            }

            if (step == null)
            {
                // The reader ran a phase the plan did not expect; show it rather than lie about it.
                step = new CompareStepViewModel(side, label);
                int insertAt = _compareSteps.Count - 1;
                _compareSteps.Insert(insertAt < 0 ? 0 : insertAt, step);
            }

            foreach (CompareStepViewModel candidate in _compareSteps)
            {
                if (candidate.State == CompareStepState.Current)
                {
                    candidate.State = CompareStepState.Done;
                }
            }

            step.State = CompareStepState.Current;
            ProgressMessage = "Reading " + side.ToLowerInvariant() + ": " + label.ToLowerInvariant() + "…";
            AdvancePercent();
        }

        /// <summary>Closes the step that is running, whatever it is.</summary>
        private void CompleteCurrentStep()
        {
            foreach (CompareStepViewModel step in _compareSteps)
            {
                if (step.State == CompareStepState.Current)
                {
                    step.State = CompareStepState.Done;
                }
            }

            AdvancePercent();
        }

        private void CompleteStep(string label)
        {
            foreach (CompareStepViewModel step in _compareSteps)
            {
                if (step.Label == label && step.State != CompareStepState.Done)
                {
                    step.State = CompareStepState.Done;
                }
            }

            AdvancePercent();
        }

        private void AdvancePercent()
        {
            int total = _compareSteps.Count;
            if (total == 0)
            {
                return;
            }

            int done = 0;
            foreach (CompareStepViewModel step in _compareSteps)
            {
                if (step.State == CompareStepState.Done)
                {
                    done++;
                }
            }

            int percent = (int)Math.Round(done * 100.0 / total);
            if (percent > ProgressPercent)
            {
                ProgressPercent = percent;
            }

            OnPropertyChanged("ProgressStepsText");
        }

        private void MarkStaleIfNeeded(string propertyName)
        {
            if (propertyName == "Database" || propertyName == "Server")
            {
                IsCompareStale = _result != null;
            }
        }

        /// <summary>Fills the picker for one side from the server itself.</summary>
        private async Task LoadDatabasesAsync(bool sourceSide)
        {
            ConnectionViewModel connection = sourceSide ? Source : Target;
            ObservableCollection<string> target = sourceSide ? SourceDatabases : TargetDatabases;
            if (connection == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(connection.Server))
            {
                SetDatabaseMessage(sourceSide, "Set the server name first.");
                return;
            }

            SetLoading(sourceSide, true);
            SetDatabaseMessage(sourceSide, string.Empty);
            try
            {
                var names = await Task.Run(() => connection.LoadDatabases());
                target.Clear();
                foreach (string name in names)
                {
                    target.Add(name);
                }

                SetDatabaseMessage(sourceSide, names.Count == 0 ? "No databases visible to this login." : string.Empty);
            }
            catch (Exception exception)
            {
                SetDatabaseMessage(sourceSide, exception.Message);
            }
            finally
            {
                SetLoading(sourceSide, false);
            }
        }

        private void SetLoading(bool sourceSide, bool value)
        {
            if (sourceSide)
            {
                IsLoadingSourceDatabases = value;
            }
            else
            {
                IsLoadingTargetDatabases = value;
            }
        }

        private void SetDatabaseMessage(bool sourceSide, string message)
        {
            if (sourceSide)
            {
                SourceDatabaseMessage = message;
            }
            else
            {
                TargetDatabaseMessage = message;
            }
        }

        /// <summary>Called by the picker: pick a database for one side and reload it.</summary>
        public void PickDatabase(bool sourceSide, string databaseName)
        {
            if (string.IsNullOrWhiteSpace(databaseName))
            {
                return;
            }

            ConnectionViewModel connection = sourceSide ? Source : Target;
            connection.Database = databaseName;
        }
    }
}
