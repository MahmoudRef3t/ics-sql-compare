using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;
using SchemaCompare.Core.Data;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Script;
using SchemaCompare.Desktop.Mvvm;
using SchemaCompare.Desktop.Schema;

namespace SchemaCompare.Desktop.ViewModels
{
    public enum AppTab
    {
        Schema = 0,
        Data = 1
    }

    /// <summary>
    /// The data half of the window: the per-table results, the row list and the data script. Kept in
    /// its own file so the schema code stays readable.
    /// </summary>
    public sealed partial class MainViewModel
    {
        private IDataProvider _dataProvider;
        private DataComparisonResult _dataResult;
        private AppTab _activeTab = AppTab.Schema;
        private DataTableItemViewModel _selectedDataTable;
        private string _dataScriptText = string.Empty;
        private int _dataSelectedCount;
        private string _dataSummary = "no data comparison yet";

        public ObservableCollection<DataTableItemViewModel> DataTables { get; private set; }

        public ObservableCollection<RowChangeViewModel> DataRows { get; private set; }

        public ObservableCollection<ScriptItemViewModel> DataStatements { get; private set; }

        public AsyncRelayCommand CompareDataCommand { get; private set; }

        public RelayCommand ShowSchemaTabCommand { get; private set; }

        public RelayCommand ShowDataTabCommand { get; private set; }

        private void InitializeData(IDataProvider provider)
        {
            _dataProvider = provider;
            DataTables = new ObservableCollection<DataTableItemViewModel>();
            DataRows = new ObservableCollection<RowChangeViewModel>();
            DataStatements = new ObservableCollection<ScriptItemViewModel>();

            CompareDataCommand = new AsyncRelayCommand(CompareDataAsync, CanCompareData);
            ShowSchemaTabCommand = new RelayCommand(delegate { ActiveTab = AppTab.Schema; });
            ShowDataTabCommand = new RelayCommand(delegate { ActiveTab = AppTab.Data; });
        }

        public bool IsDataAvailable
        {
            get { return _dataProvider != null; }
        }

        public AppTab ActiveTab
        {
            get { return _activeTab; }
            set
            {
                if (_activeTab == value)
                {
                    return;
                }

                _activeTab = value;
                OnPropertyChanged("ActiveTab");
                OnPropertyChanged("IsSchemaTab");
                OnPropertyChanged("IsDataTab");
                OnPropertyChanged("DrawerTitle");
                OnPropertyChanged("DrawerStatements");
                OnPropertyChanged("DrawerScriptText");
                OnPropertyChanged("DrawerSelectedCount");
                OnPropertyChanged("HasActiveStatements");
                ExportScriptCommand.RaiseCanExecuteChanged();
                SelectAllStatementsCommand.RaiseCanExecuteChanged();
                ClearStatementSelectionCommand.RaiseCanExecuteChanged();
            }
        }

        public bool IsSchemaTab
        {
            get { return _activeTab == AppTab.Schema; }
        }

        public bool IsDataTab
        {
            get { return _activeTab == AppTab.Data; }
        }

        public string DrawerTitle
        {
            get { return IsDataTab ? "Data script" : "Sync script" ; }
        }

        /// <summary>What the bottom drawer shows: the schema script or the data script.</summary>
        public ObservableCollection<ScriptItemViewModel> DrawerStatements
        {
            get { return IsDataTab ? DataStatements : Statements; }
        }

        public string DrawerScriptText
        {
            get { return IsDataTab ? DataScriptText : ScriptText; }
        }

        public int DrawerSelectedCount
        {
            get { return IsDataTab ? DataSelectedCount : SelectedStatementCount; }
        }

        public bool HasActiveStatements
        {
            get { return DrawerStatements.Count > 0; }
        }

        private ObservableCollection<ScriptItemViewModel> ActiveStatements
        {
            get { return DrawerStatements; }
        }

        public string DataSummary
        {
            get { return _dataSummary; }
            private set { SetProperty(ref _dataSummary, value); }
        }

        public string DataScriptText
        {
            get { return _dataScriptText; }
            private set { SetProperty(ref _dataScriptText, value); }
        }

        public int DataSelectedCount
        {
            get { return _dataSelectedCount; }
            private set { SetProperty(ref _dataSelectedCount, value); }
        }

        public bool HasDataComparison
        {
            get { return _dataResult != null; }
        }

        public DataComparisonResult DataResult
        {
            get { return _dataResult; }
        }

        public DataTableItemViewModel SelectedDataTable
        {
            get { return _selectedDataTable; }
            set
            {
                if (SetProperty(ref _selectedDataTable, value))
                {
                    ShowDataRows(value);
                }
            }
        }

        private bool CanCompareData()
        {
            return !IsBusy
                && _dataProvider != null
                && Source.IsConfigured
                && Target.IsConfigured
                && _sourceSchema != null
                && _targetSchema != null;
        }

        private async Task CompareDataAsync()
        {
            IsBusy = true;
            StatusText = "Comparing data…";
            CompareCommand.RaiseCanExecuteChanged();
            try
            {
                string sourceConnection = Source.BuildConnectionString();
                string targetConnection = Target.BuildConnectionString();
                var engine = new DataComparisonEngine(
                    new DataProviderTableReader(_dataProvider, sourceConnection),
                    new DataProviderTableReader(_dataProvider, targetConnection),
                    new DataCompareOptions());

                DatabaseSchema source = _sourceSchema;
                DatabaseSchema target = _targetSchema;
                DataComparisonResult result = await Task.Run(delegate { return engine.Compare(source, target); });
                ApplyDataResult(result);
            }
            catch (Exception exception)
            {
                StatusText = "Data compare failed: " + exception.Message;
            }
            finally
            {
                IsBusy = false;
                CompareCommand.RaiseCanExecuteChanged();
                CompareDataCommand.RaiseCanExecuteChanged();
            }
        }

        /// <summary>Shared by a real data comparison and by tests.</summary>
        public void ApplyDataResult(DataComparisonResult result)
        {
            _dataResult = result;

            DataTables.Clear();
            DataTableItemViewModel firstWithChanges = null;
            DataTableItemViewModel firstCompared = null;
            foreach (TableDataResult table in result.Tables)
            {
                var item = new DataTableItemViewModel(table);
                DataTables.Add(item);
                if (item.ChangeCount > 0 && firstWithChanges == null)
                {
                    firstWithChanges = item;
                }

                if (!item.IsSkipped && firstCompared == null)
                {
                    firstCompared = item;
                }
            }

            RebuildDataStatements();

            string duration = " · " + result.Elapsed.TotalSeconds.ToString("0.0") + " s";
            DataSummary = result.Summary + duration;
            StatusText = "Data: " + result.Summary + duration;
            ActiveTab = AppTab.Data;
            SelectedDataTable = firstWithChanges ?? firstCompared;

            OnPropertyChanged("HasDataComparison");
            CompareDataCommand.RaiseCanExecuteChanged();
            RecordDataHistory();
        }

        /// <summary>Called when the schema comparison changes: old row results no longer apply.</summary>
        private void ResetData()
        {
            _dataResult = null;
            DataTables.Clear();
            DataRows.Clear();
            foreach (ScriptItemViewModel previous in DataStatements)
            {
                previous.SelectionChanged -= OnDataStatementSelectionChanged;
            }

            DataStatements.Clear();
            DataScriptText = string.Empty;
            DataSelectedCount = 0;
            DataSummary = "no data comparison yet";
            _selectedDataTable = null;
            OnPropertyChanged("SelectedDataTable");
            OnPropertyChanged("HasDataComparison");
            CompareDataCommand.RaiseCanExecuteChanged();
        }

        private void RebuildDataStatements()
        {
            foreach (ScriptItemViewModel previous in DataStatements)
            {
                previous.SelectionChanged -= OnDataStatementSelectionChanged;
            }

            DataStatements.Clear();
            if (_dataResult == null)
            {
                DataScriptText = string.Empty;
                DataSelectedCount = 0;
                return;
            }

            List<ScriptStatement> generated = DataScriptBuilder.Build(_dataResult, new DataScriptOptions());
            foreach (ScriptStatement statement in generated)
            {
                var item = new ScriptItemViewModel(statement);
                item.SelectionChanged += OnDataStatementSelectionChanged;
                DataStatements.Add(item);
            }

            UpdateDataScriptText();
            OnPropertyChanged("DrawerStatements");
            ExportScriptCommand.RaiseCanExecuteChanged();
            SelectAllStatementsCommand.RaiseCanExecuteChanged();
            ClearStatementSelectionCommand.RaiseCanExecuteChanged();
        }

        private void OnDataStatementSelectionChanged(object sender, EventArgs e)
        {
            UpdateDataScriptText();
        }

        private void UpdateDataScriptText()
        {
            DataScriptText = BuildDataScriptText();
            int selected = 0;
            foreach (ScriptItemViewModel item in DataStatements)
            {
                if (item.IsSelected)
                {
                    selected++;
                }
            }

            DataSelectedCount = selected;
            if (IsDataTab)
            {
                OnPropertyChanged("DrawerScriptText");
                OnPropertyChanged("DrawerSelectedCount");
            }
        }

        public string BuildDataScriptText()
        {
            SyncScriptOptions options = SyncScriptOptions.ForTargetVersion(_targetSchema == null ? null : _targetSchema.ProductVersion);
            var statements = new List<ScriptStatement>();
            foreach (ScriptItemViewModel item in DataStatements)
            {
                statements.Add(item.Statement);
            }

            return SyncScriptRenderer.Render(
                statements,
                options,
                SourceLabel,
                TargetLabel,
                DateTime.UtcNow,
                "data sync script");
        }

        public string BuildActiveScriptText()
        {
            return IsDataTab ? BuildDataScriptText() : BuildScriptText();
        }

        private void ShowDataRows(DataTableItemViewModel table)
        {
            DataRows.Clear();
            if (table == null || table.Model == null)
            {
                return;
            }

            foreach (RowChange change in table.Model.Changes)
            {
                DataRows.Add(new RowChangeViewModel(change));
            }
        }
    }
}
