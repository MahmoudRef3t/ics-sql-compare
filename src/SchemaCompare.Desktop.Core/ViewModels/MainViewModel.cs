using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SchemaCompare.Core;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Demo;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Script;
using SchemaCompare.Desktop.Mvvm;
using SchemaCompare.Desktop.Schema;
using SchemaCompare.Desktop.Security;
using SchemaCompare.Desktop.Settings;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>
    /// Everything the main window binds to. No WPF types here on purpose: the whole screen can be
    /// exercised from tests and from the CLI, and the XAML stays a thin skin over this.
    /// </summary>
    public sealed partial class MainViewModel : ObservableObject
    {
        private readonly ISchemaProvider _provider;
        private readonly SettingsService _settings;
        private readonly ThemeService _themes;
        private readonly AccentService _accents;

        private SchemaComparisonResult _result;
        private DatabaseSchema _sourceSchema;
        private DatabaseSchema _targetSchema;
        private DifferenceItemViewModel _selectedDifference;
        private bool _isBusy;
        private string _statusText = "Ready";
        private string _compareSummary = "no comparison yet";
        private string _sourceLabel = "(no source)";
        private string _targetLabel = "(no target)";
        private string _sourceDdl = string.Empty;
        private string _targetDdl = string.Empty;
        private string _scriptText = string.Empty;
        private int _selectedStatementCount;
        private DifferenceFilter _filter = DifferenceFilter.All;
        private string _objectSearch = string.Empty;
        private readonly SchemaScope _scope = SchemaScope.All();
        private SchemaScope _readScope = SchemaScope.All();

        public MainViewModel(
            ISchemaProvider provider,
            SettingsService settings,
            ThemeService themes,
            IDataProvider dataProvider = null,
            ISecretProtector protector = null,
            AccentService accents = null)
        {
            if (provider == null)
            {
                throw new ArgumentNullException("provider");
            }

            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            if (themes == null)
            {
                throw new ArgumentNullException("themes");
            }

            _provider = provider;
            _settings = settings;
            _themes = themes;
            _accents = accents;

            Source = new ConnectionViewModel();
            Target = new ConnectionViewModel();
            InitializeGroups();
            Differences = new ObservableCollection<DifferenceItemViewModel>();
            VisibleDifferences = new ObservableCollection<DifferenceItemViewModel>();
            Details = new ObservableCollection<ChangeRowViewModel>();
            Statements = new ObservableCollection<ScriptItemViewModel>();

            CompareCommand = new AsyncRelayCommand(CompareAsync, CanCompare);
            InitializeProgress();
            ToggleThemeCommand = new RelayCommand(ToggleTheme);
            InitializeWorkspace(protector);
            InitializeData(dataProvider);
            ExportScriptCommand = new RelayCommand(RequestExport, () => HasActiveStatements);
            SelectAllStatementsCommand = new RelayCommand(() => SetAllStatements(true), () => HasActiveStatements);
            ClearStatementSelectionCommand = new RelayCommand(() => SetAllStatements(false), () => HasActiveStatements);
            ShowAllCommand = new RelayCommand(() => SetFilter(DifferenceFilter.All));
            ShowChangedCommand = new RelayCommand(() => SetFilter(DifferenceFilter.Changed));
            ShowSourceOnlyCommand = new RelayCommand(() => SetFilter(DifferenceFilter.SourceOnly));
            ShowTargetOnlyCommand = new RelayCommand(() => SetFilter(DifferenceFilter.TargetOnly));
            ResetScopeCommand = new RelayCommand(ResetScope);

            TypeFilters = new ObservableCollection<ObjectTypeFilterViewModel>();
            foreach (SchemaObjectCategory category in SchemaScope.Categories())
            {
                TypeFilters.Add(new ObjectTypeFilterViewModel(category, _scope, OnTypeFilterChanged));
            }

            Source.PropertyChanged += OnConnectionChanged;
            Target.PropertyChanged += OnConnectionChanged;

            // The label must follow whatever was actually applied, so it is driven by the theme
            // service rather than by the click that changed it.
            _themes.ThemeChanged += OnThemeChanged;
            LoadSavedConnections();
        }

        /// <summary>The accent service the connect screen uses; null when the app has none.</summary>
        public AccentService Accents
        {
            get { return _accents; }
        }

        public ConnectionViewModel Source { get; private set; }

        public ConnectionViewModel Target { get; private set; }

        public ObservableCollection<DifferenceItemViewModel> Differences { get; private set; }

        /// <summary>The list actually shown: Differences narrowed by the chip the user picked.</summary>
        public ObservableCollection<DifferenceItemViewModel> VisibleDifferences { get; private set; }

        public ObservableCollection<ChangeRowViewModel> Details { get; private set; }

        public ObservableCollection<ScriptItemViewModel> Statements { get; private set; }

        /// <summary>The seven type pills in the filter bar; they decide what is read and scripted.</summary>
        public ObservableCollection<ObjectTypeFilterViewModel> TypeFilters { get; private set; }

        public RelayCommand ResetScopeCommand { get; private set; }

        public AsyncRelayCommand CompareCommand { get; private set; }

        public RelayCommand ToggleThemeCommand { get; private set; }

        public RelayCommand ExportScriptCommand { get; private set; }

        public RelayCommand SelectAllStatementsCommand { get; private set; }

        public RelayCommand ClearStatementSelectionCommand { get; private set; }

        public RelayCommand ShowAllCommand { get; private set; }

        public RelayCommand ShowChangedCommand { get; private set; }

        public RelayCommand ShowSourceOnlyCommand { get; private set; }

        public RelayCommand ShowTargetOnlyCommand { get; private set; }

        /// <summary>The live scope behind the pills; the reader and the comparer both take a copy.</summary>
        public SchemaScope Scope
        {
            get { return _scope; }
        }

        public string ProductTitle
        {
            get { return ProductInfo.Title; }
        }

        /// <summary>What the object list is searched by, so a 200-object list is one word away.</summary>
        public string ObjectSearch
        {
            get { return _objectSearch; }
            set
            {
                if (SetProperty(ref _objectSearch, value))
                {
                    ApplyFilter();
                }
            }
        }

        /// <summary>The line in the script drawer that says what the filter let through.</summary>
        public string ScopeSummary
        {
            get
            {
                int off = 0;
                foreach (SchemaObjectCategory category in SchemaScope.Categories())
                {
                    if (!_scope[category])
                    {
                        off++;
                    }
                }

                if (off == 0)
                {
                    return "Scope: all 7 object types";
                }

                return "Scope: " + _scope.Describe() + " only · " + off + (off == 1 ? " type off" : " types off");
            }
        }

        /// <summary>True while the object list has nothing to show, so the panel can explain itself.</summary>
        public bool IsListEmpty
        {
            get { return VisibleDifferences.Count == 0; }
        }

        public string ListEmptyTitle
        {
            get
            {
                if (HasStatusDetail)
                {
                    return "The comparison did not finish";
                }

                if (_result == null)
                {
                    return "Nothing compared yet";
                }

                return "No differences in the types you ticked";
            }
        }

        public string ListEmptyText
        {
            get
            {
                if (HasStatusDetail)
                {
                    return StatusText + " - the full message is under the status bar.";
                }

                if (_result == null)
                {
                    return "Set the source and the target above, then press Compare.";
                }

                return "Every object in scope matches on both sides. Tick more types or press Reset.";
            }
        }

        public bool IsDetailEmpty
        {
            get { return SelectedDifference == null; }
        }

        public bool ScopeIsPartial
        {
            get
            {
                foreach (SchemaObjectCategory category in SchemaScope.Categories())
                {
                    if (!_scope[category])
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public DifferenceFilter Filter
        {
            get { return _filter; }
            private set
            {
                if (SetProperty(ref _filter, value))
                {
                    ApplyFilter();
                }
            }
        }

        public int SourceOnlyCount
        {
            get { return Count(DifferenceKind.SourceOnly); }
        }

        public int TargetOnlyCount
        {
            get { return Count(DifferenceKind.TargetOnly); }
        }

        public int ModifiedCount
        {
            get { return Count(DifferenceKind.Modified); }
        }

        public ThemeService Themes
        {
            get { return _themes; }
        }

        /// <summary>Raised when the user asks to save the script; the window owns the file dialog.</summary>
        public event EventHandler ExportRequested;

        public string ThemeName
        {
            get { return _themes.Current == AppTheme.Dark ? "Dark" : "Light"; }
        }

        public bool IsDarkTheme
        {
            get { return _themes.Current == AppTheme.Dark; }
        }

        public bool IsBusy
        {
            get { return _isBusy; }
            private set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    OnPropertyChanged("IsIdle");
                }
            }
        }

        public bool IsIdle
        {
            get { return !_isBusy; }
        }

        public string StatusText
        {
            get { return _statusText; }
            private set
            {
                if (SetProperty(ref _statusText, value) && HasStatusDetail)
                {
                    // Any ordinary status message clears the error line under it.
                    StatusDetail = string.Empty;
                    HasStatusDetail = false;
                }
            }
        }

        public string CompareSummary
        {
            get { return _compareSummary; }
            private set { SetProperty(ref _compareSummary, value); }
        }

        public string SourceLabel
        {
            get { return _sourceLabel; }
            private set { SetProperty(ref _sourceLabel, value); }
        }

        public string TargetLabel
        {
            get { return _targetLabel; }
            private set { SetProperty(ref _targetLabel, value); }
        }

        public string SourceDdl
        {
            get { return _sourceDdl; }
            private set { SetProperty(ref _sourceDdl, value); }
        }

        public string TargetDdl
        {
            get { return _targetDdl; }
            private set { SetProperty(ref _targetDdl, value); }
        }

        public string ScriptText
        {
            get { return _scriptText; }
            private set { SetProperty(ref _scriptText, value); }
        }

        public int SelectedStatementCount
        {
            get { return _selectedStatementCount; }
            private set { SetProperty(ref _selectedStatementCount, value); }
        }

        public int ChangedObjectCount
        {
            get { return _result == null ? 0 : _result.ChangeCount; }
        }

        public DifferenceItemViewModel SelectedDifference
        {
            get { return _selectedDifference; }
            set
            {
                if (SetProperty(ref _selectedDifference, value))
                {
                    ShowDetails(value);
                    OnPropertyChanged("IsDetailEmpty");
                }
            }
        }

        public DatabaseSchema SourceSchema
        {
            get { return _sourceSchema; }
        }

        public DatabaseSchema TargetSchema
        {
            get { return _targetSchema; }
        }

        // ------------------------------------------------------------- actions

        private bool CanCompare()
        {
            return !IsBusy && Source.IsConfigured && Target.IsConfigured;
        }

        private async Task CompareAsync()
        {
            IsBusy = true;
            StatusText = "Reading both databases…";
            var stopwatch = Stopwatch.StartNew();
            try
            {
                string sourceConnection = Source.BuildConnectionString();
                string targetConnection = Target.BuildConnectionString();

                // Only the ticked types are read at all, so an excluded type cannot leak into the
                // object list, the DDL panes or the generated script.
                SchemaScope scope = _scope.Clone();
                if (scope.IsEmpty)
                {
                    StatusText = "Tick at least one object type in the filter bar, otherwise there is nothing to compare.";
                    return;
                }

                BeginProgress(scope);
                DatabaseSchema source = await Task.Run(() => _provider.Read(sourceConnection, scope, phase => ReportPhase(0, phase)));
                CompleteCurrentStep();
                DatabaseSchema target = await Task.Run(() => _provider.Read(targetConnection, scope, phase => ReportPhase(1, phase)));
                CompleteCurrentStep();
                _readScope = scope;
                stopwatch.Stop();

                PersistConnections();
                ApplySchemas(source, target, stopwatch.Elapsed);
                CompleteStep("Compare and build the script");
                IsCompareStale = false;
            }
            catch (Exception exception)
            {
                ReportFailure("Compare failed", exception);
            }
            finally
            {
                EndProgress();
                IsBusy = false;
                CompareCommand.RaiseCanExecuteChanged();
            }
        }

        /// <summary>Shared by a real comparison and by the demo screen.</summary>
        public void ApplySchemas(DatabaseSchema source, DatabaseSchema target, TimeSpan? elapsed = null)
        {
            _sourceSchema = source;
            _targetSchema = target;
            SourceLabel = source.DisplayName;
            TargetLabel = target.DisplayName;
            RebuildResult(elapsed);
            ResetData();
            RecordSchemaHistory();
        }

        /// <summary>
        /// Compares the two schemas already in hand with the current scope. Called after a read and
        /// again whenever a type pill is toggled, which costs no database round trip.
        /// </summary>
        private void RebuildResult(TimeSpan? elapsed)
        {
            if (_sourceSchema == null || _targetSchema == null)
            {
                return;
            }

            var options = new ComparisonOptions { Scope = _scope.Clone() };
            _result = new SchemaComparer(options).Compare(_sourceSchema, _targetSchema);

            Differences.Clear();
            foreach (ObjectDifference difference in _result.Differences)
            {
                if (difference.Kind != DifferenceKind.Identical)
                {
                    Differences.Add(new DifferenceItemViewModel(difference));
                }
            }

            RebuildStatements();
            ApplyFilter();
            SelectedDifference = VisibleDifferences.Count > 0 ? VisibleDifferences[0] : null;

            int objects = CountInScopeObjects(_sourceSchema);
            string duration = elapsed.HasValue ? " · " + elapsed.Value.TotalSeconds.ToString("0.0") + " s" : string.Empty;
            CompareSummary = objects + " objects · " + ChangedObjectCount + " changed" + duration;
            StatusText = Differences.Count == 0 ? "No differences" : "Compared " + objects + " objects" + duration;
            OnPropertyChanged("ChangedObjectCount");
            OnPropertyChanged("SourceOnlyCount");
            OnPropertyChanged("TargetOnlyCount");
            OnPropertyChanged("ModifiedCount");
            OnPropertyChanged("ScopeSummary");
            OnPropertyChanged("ScopeIsPartial");
            UpdateTypeCounts();
            ApplySkippedTypes();
            ApplyGroupCollapse();
            OnPropertyChanged("IsListEmpty");
            OnPropertyChanged("ListEmptyTitle");
            OnPropertyChanged("ListEmptyText");
            OnPropertyChanged("IsDetailEmpty");
        }

        /// <summary>
        /// Turns what the server refused to answer for into a greyed-out pill and one honest line in
        /// the status bar, instead of a comparison that dies on an object type nobody asked about.
        /// </summary>
        private void ApplySkippedTypes()
        {
            foreach (ObjectTypeFilterViewModel filter in TypeFilters)
            {
                filter.MarkAvailable();
            }

            var skipped = new List<SkippedObjectType>();
            CollectSkipped(_sourceSchema, skipped);
            CollectSkipped(_targetSchema, skipped);
            if (skipped.Count == 0)
            {
                return;
            }

            var seen = new List<SchemaObjectCategory>();
            var names = new StringBuilder();
            string firstReason = null;
            foreach (SkippedObjectType item in skipped)
            {
                if (seen.Contains(item.Category))
                {
                    continue;
                }

                seen.Add(item.Category);
                if (firstReason == null)
                {
                    firstReason = item.Reason;
                }

                foreach (ObjectTypeFilterViewModel filter in TypeFilters)
                {
                    if (filter.Category == item.Category)
                    {
                        filter.MarkUnavailable(item.Reason);
                    }
                }

                if (names.Length > 0)
                {
                    names.Append(", ");
                }

                names.Append(SchemaScope.Label(item.Category).ToLowerInvariant());
            }

            StatusText = StatusText + " · skipped: " + names + " (" + firstReason + ")";
            OnPropertyChanged("ScopeSummary");
            OnPropertyChanged("ScopeIsPartial");
        }

        private static void CollectSkipped(DatabaseSchema schema, List<SkippedObjectType> target)
        {
            if (schema == null || schema.SkippedTypes == null)
            {
                return;
            }

            foreach (SkippedObjectType item in schema.SkippedTypes)
            {
                target.Add(item);
            }
        }

        /// <summary>How many objects of the scope the source actually holds - the number the header shows.</summary>
        private int CountInScopeObjects(DatabaseSchema schema)
        {
            int count = 0;
            if (_scope.Tables)
            {
                count += schema.Tables.Count;
            }

            foreach (ProgrammableObjectSchema item in schema.ProgrammableObjects)
            {
                if (_scope.Includes(item.Kind))
                {
                    count++;
                }
            }

            if (_scope.Sequences)
            {
                count += schema.Sequences.Count;
            }

            if (_scope.Synonyms)
            {
                count += schema.Synonyms.Count;
            }

            return count;
        }

        /// <summary>Fills the badge on every pill with the changed objects of that type.</summary>
        private void UpdateTypeCounts()
        {
            var counts = new Dictionary<SchemaObjectCategory, int>();
            foreach (SchemaObjectCategory category in SchemaScope.Categories())
            {
                counts[category] = 0;
            }

            foreach (DifferenceItemViewModel item in Differences)
            {
                switch (item.Key.Kind)
                {
                    case ObjectKind.Table:
                        counts[SchemaObjectCategory.Tables]++;
                        if (HasIndexChange(item.Model))
                        {
                            counts[SchemaObjectCategory.Indexes]++;
                        }

                        break;
                    case ObjectKind.View:
                        counts[SchemaObjectCategory.Views]++;
                        break;
                    case ObjectKind.StoredProcedure:
                        counts[SchemaObjectCategory.Procedures]++;
                        break;
                    case ObjectKind.ScalarFunction:
                    case ObjectKind.InlineTableFunction:
                    case ObjectKind.TableValuedFunction:
                        counts[SchemaObjectCategory.Functions]++;
                        break;
                    case ObjectKind.Trigger:
                        counts[SchemaObjectCategory.Tables]++;
                        break;
                    case ObjectKind.Sequence:
                        counts[SchemaObjectCategory.Sequences]++;
                        break;
                    case ObjectKind.Synonym:
                        counts[SchemaObjectCategory.Synonyms]++;
                        break;
                }
            }

            foreach (ObjectTypeFilterViewModel filter in TypeFilters)
            {
                filter.Count = counts[filter.Category];
            }
        }

        private static bool HasIndexChange(ObjectDifference difference)
        {
            foreach (ChangeDetail detail in difference.Details)
            {
                if (detail.Scope == ChangeScope.Index)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A pill was toggled. Switching a type off is answered from the schemas already in hand;
        /// switching on a type that the last read skipped needs a fresh read before it can be shown.
        /// </summary>
        private void OnTypeFilterChanged(ObjectTypeFilterViewModel filter)
        {
            OnPropertyChanged("ScopeSummary");
            OnPropertyChanged("ScopeIsPartial");

            if (_sourceSchema == null || _targetSchema == null)
            {
                return;
            }

            if (!_readScope.Covers(_scope) && Source.IsConfigured && Target.IsConfigured && !IsBusy)
            {
                StatusText = "Reading the object types you just switched on…";
                CompareCommand.Execute(null);
                return;
            }

            RebuildResult(null);
            if (Differences.Count == 0)
            {
                StatusText = "No differences in the types you have ticked.";
            }
        }

        private void ResetScope()
        {
            foreach (ObjectTypeFilterViewModel filter in TypeFilters)
            {
                filter.IsIncluded = true;
            }

            StatusText = "All object types are back in scope.";
        }

        private void SetFilter(DifferenceFilter filter)
        {
            Filter = filter;
        }

        private void ApplyFilter()
        {
            VisibleDifferences.Clear();
            foreach (DifferenceItemViewModel item in Differences)
            {
                if (Matches(item))
                {
                    VisibleDifferences.Add(item);
                }
            }

            if (SelectedDifference != null && !VisibleDifferences.Contains(SelectedDifference))
            {
                SelectedDifference = VisibleDifferences.Count > 0 ? VisibleDifferences[0] : null;
            }

            OnPropertyChanged("IsListEmpty");
            OnPropertyChanged("ListEmptyTitle");
            OnPropertyChanged("ListEmptyText");
            OnPropertyChanged("IsDetailEmpty");
        }

        private bool Matches(DifferenceItemViewModel item)
        {
            if (!_scope.Includes(item.Key.Kind))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(_objectSearch)
                && item.FullName.IndexOf(_objectSearch.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            switch (_filter)
            {
                case DifferenceFilter.Changed:
                    return item.Kind == DifferenceKind.Modified;
                case DifferenceFilter.SourceOnly:
                    return item.Kind == DifferenceKind.SourceOnly;
                case DifferenceFilter.TargetOnly:
                    return item.Kind == DifferenceKind.TargetOnly;
                default:
                    return true;
            }
        }

        private int Count(DifferenceKind kind)
        {
            int count = 0;
            foreach (DifferenceItemViewModel item in Differences)
            {
                if (item.Kind == kind)
                {
                    count++;
                }
            }

            return count;
        }

        public void LoadDemo()
        {
            _readScope = SchemaScope.All(); // the demo schemas carry every object type
            Source.Server = "SRV-SQL01";
            Source.Database = "CityLand_Prod";
            Target.Server = "SRV-SQL01";
            Target.Database = "CityLand_Test";
            ApplySchemas(DemoSchemas.Source(), DemoSchemas.Target(), TimeSpan.FromMilliseconds(1200));
            StatusText = "Demo data — set the two connections and press Compare to read the real databases";
        }

        public string BuildScriptText()
        {
            SyncScriptOptions options = SyncScriptOptions.ForTargetVersion(_targetSchema == null ? null : _targetSchema.ProductVersion);
            var statements = new List<ScriptStatement>();
            foreach (ScriptItemViewModel item in Statements)
            {
                statements.Add(item.Statement);
            }

            return SyncScriptRenderer.Render(
                statements,
                options,
                SourceLabel,
                TargetLabel,
                DateTime.UtcNow);
        }

        public void ExportScriptTo(string path)
        {
            System.IO.File.WriteAllText(path, BuildActiveScriptText());
            StatusText = "Script saved to " + path;
        }

        // ------------------------------------------------------------- helpers

        private void RebuildStatements()
        {
            foreach (ScriptItemViewModel previous in Statements)
            {
                previous.SelectionChanged -= OnStatementSelectionChanged;
            }

            Statements.Clear();
            if (_result == null)
            {
                ScriptText = string.Empty;
                SelectedStatementCount = 0;
                return;
            }

            SyncScriptOptions options = SyncScriptOptions.ForTargetVersion(_targetSchema == null ? null : _targetSchema.ProductVersion);
            List<ScriptStatement> generated = new SyncScriptGenerator(options).Generate(_result);
            foreach (ScriptStatement statement in generated)
            {
                var item = new ScriptItemViewModel(statement);
                item.SelectionChanged += OnStatementSelectionChanged;
                Statements.Add(item);
            }

            UpdateScriptText();
            ExportScriptCommand.RaiseCanExecuteChanged();
            SelectAllStatementsCommand.RaiseCanExecuteChanged();
            ClearStatementSelectionCommand.RaiseCanExecuteChanged();
        }

        private void OnStatementSelectionChanged(object sender, EventArgs e)
        {
            UpdateScriptText();
        }

        private void UpdateScriptText()
        {
            ScriptText = BuildScriptText();
            int selected = 0;
            foreach (ScriptItemViewModel item in Statements)
            {
                if (item.IsSelected)
                {
                    selected++;
                }
            }

            SelectedStatementCount = selected;
        }

        private void SetAllStatements(bool selected)
        {
            foreach (ScriptItemViewModel item in ActiveStatements)
            {
                item.IsSelected = selected;
            }
        }

        private void ShowDetails(DifferenceItemViewModel difference)
        {
            Details.Clear();
            if (difference == null)
            {
                SourceDdl = string.Empty;
                TargetDdl = string.Empty;
                return;
            }

            foreach (ChangeDetail detail in difference.Model.Details)
            {
                Details.Add(ChangeRowViewModel.FromDetail(detail));
            }

            SourceDdl = DdlTextBuilder.ForObject(_sourceSchema, difference.Key);
            TargetDdl = DdlTextBuilder.ForObject(_targetSchema, difference.Key);
        }

        private void ToggleTheme()
        {
            _themes.Toggle();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            OnPropertyChanged("ThemeName");
            OnPropertyChanged("IsDarkTheme");
            StatusText = "Theme: " + ThemeName;
        }

        private void RequestExport()
        {
            EventHandler handler = ExportRequested;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void OnConnectionChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "IsConfigured")
            {
                CompareCommand.RaiseCanExecuteChanged();
            }

            MarkStaleIfNeeded(e.PropertyName);
        }

        private void LoadSavedConnections()
        {
            Source.LoadFrom(_settings.Current.SourceConnectionString);
            Target.LoadFrom(_settings.Current.TargetConnectionString);
        }

        private void PersistConnections()
        {
            _settings.Current.SourceConnectionString = Source.BuildPersistedConnectionString();
            _settings.Current.TargetConnectionString = Target.BuildPersistedConnectionString();
            _settings.Save();
        }
    }
}
