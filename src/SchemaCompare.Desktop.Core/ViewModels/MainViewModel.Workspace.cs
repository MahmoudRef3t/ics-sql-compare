using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using SchemaCompare.Core;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.History;
using SchemaCompare.Core.Reporting;
using SchemaCompare.Core.Script;
using SchemaCompare.Core.Snapshots;
using SchemaCompare.Desktop.Security;
using SchemaCompare.Desktop.Settings;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>
    /// The parts of the window that are about the work rather than one comparison: snapshots, the
    /// history file, the exported report and the apply step. Kept in its own file for readability.
    /// </summary>
    public sealed partial class MainViewModel
    {
        private ISecretProtector _protector;
        private SchemaSnapshotStore _snapshotStore;
        private HistoryStore _historyStore;
        private SnapshotFile _selectedSnapshot;
        private string _newSnapshotName = string.Empty;

        public ObservableCollection<SnapshotFile> Snapshots { get; private set; }

        public ObservableCollection<ComparisonHistoryEntry> HistoryEntries { get; private set; }

        private void InitializeWorkspace(ISecretProtector protector)
        {
            _protector = protector ?? new PlainSecretProtector();
            Snapshots = new ObservableCollection<SnapshotFile>();
            HistoryEntries = new ObservableCollection<ComparisonHistoryEntry>();
        }

        public ISecretProtector Protector
        {
            get { return _protector ?? (_protector = new PlainSecretProtector()); }
        }

        public SchemaSnapshotStore SnapshotStore
        {
            get { return _snapshotStore ?? (_snapshotStore = new SchemaSnapshotStore(AppPaths.SnapshotFolder)); }
        }

        public HistoryStore HistoryStore
        {
            get { return _historyStore ?? (_historyStore = new HistoryStore(AppPaths.HistoryFile)); }
        }

        public SnapshotFile SelectedSnapshot
        {
            get { return _selectedSnapshot; }
            set { SetProperty(ref _selectedSnapshot, value); }
        }

        public string NewSnapshotName
        {
            get { return _newSnapshotName; }
            set { SetProperty(ref _newSnapshotName, value); }
        }

        /// <summary>The statements the apply window will run: the selected ones on the active tab.</summary>
        public List<ScriptStatement> SelectedStatements()
        {
            var list = new List<ScriptStatement>();
            foreach (ScriptItemViewModel item in ActiveStatements)
            {
                if (item.IsSelected && !item.Statement.IsManual)
                {
                    list.Add(item.Statement);
                }
            }

            return list;
        }

        public bool IsDataActive
        {
            get { return IsDataTab; }
        }

        /// <summary>
        /// The script that undoes a schema apply: the same comparison with the two sides swapped, so
        /// it restores the target's current shape. Written next to the apply log, never run automatically.
        /// </summary>
        public string BuildRollbackScriptText()
        {
            if (_sourceSchema == null || _targetSchema == null)
            {
                return string.Empty;
            }

            SchemaComparisonResult reversed = new SchemaComparer(new ComparisonOptions()).Compare(_targetSchema, _sourceSchema);
            SyncScriptOptions options = SyncScriptOptions.ForTargetVersion(_sourceSchema.ProductVersion);
            List<ScriptStatement> statements = new SyncScriptGenerator(options).Generate(reversed);
            return SyncScriptRenderer.Render(statements, options, TargetLabel, SourceLabel, DateTime.UtcNow, "rollback script (undo the apply)");
        }

        public ApplyViewModel CreateApplyViewModel()
        {
            return new ApplyViewModel(
                SelectedStatements(),
                TargetLabel,
                Target.BuildConnectionString(),
                IsDataTab ? string.Empty : BuildRollbackScriptText(),
                _settings,
                HistoryStore,
                IsDataTab ? HistoryKind.Data : HistoryKind.Schema);
        }

        public ConnectViewModel CreateConnectViewModel()
        {
            return new ConnectViewModel(_settings, Protector, Source, Target, Accents, _themes);
        }

        // ------------------------------------------------------------ snapshots

        public void RefreshSnapshots()
        {
            Snapshots.Clear();
            try
            {
                foreach (SnapshotFile file in SnapshotStore.List())
                {
                    Snapshots.Add(file);
                }
            }
            catch (Exception exception)
            {
                StatusText = "Snapshots could not be read: " + exception.Message;
            }
        }

        /// <summary>Captures the source schema as it is on screen right now.</summary>
        public SnapshotFile SaveSnapshot(string name)
        {
            if (_sourceSchema == null)
            {
                StatusText = "Compare first: there is no source schema to save yet.";
                return null;
            }

            var snapshot = new SchemaSnapshot
            {
                Name = string.IsNullOrWhiteSpace(name) ? DefaultSnapshotName() : name.Trim(),
                CapturedAtUtc = DateTime.UtcNow,
                SourceLabel = SourceLabel,
                ProductVersion = _sourceSchema.ProductVersion,
                Schema = _sourceSchema
            };

            try
            {
                SnapshotStore.Save(snapshot);
                RefreshSnapshots();
                StatusText = "Snapshot \"" + snapshot.Name + "\" saved (" + snapshot.ObjectCount + " objects).";
                NewSnapshotName = string.Empty;
                SnapshotFile saved = null;
                foreach (SnapshotFile file in Snapshots)
                {
                    if (file.Snapshot != null && file.Name == snapshot.Name)
                    {
                        saved = file;
                        break;
                    }
                }

                SelectedSnapshot = saved;
                return saved;
            }
            catch (Exception exception)
            {
                StatusText = "The snapshot could not be saved: " + exception.Message;
                return null;
            }
        }

        public void DeleteSnapshot(SnapshotFile file)
        {
            try
            {
                SnapshotStore.Delete(file);
                RefreshSnapshots();
                StatusText = "Snapshot deleted.";
            }
            catch (Exception exception)
            {
                StatusText = "The snapshot could not be deleted: " + exception.Message;
            }
        }

        /// <summary>
        /// Compares a saved snapshot (as the source) with the live target, so "what changed since we
        /// took the snapshot" is one click.
        /// </summary>
        public void CompareSnapshotWithTarget(SnapshotFile file)
        {
            if (file == null || file.Snapshot == null || file.Snapshot.Schema == null)
            {
                StatusText = "Pick a snapshot first.";
                return;
            }

            if (!Target.IsConfigured)
            {
                StatusText = "Set the target connection first.";
                return;
            }

            try
            {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                Core.Model.DatabaseSchema target = _provider.Read(Target.BuildConnectionString(), Scope.Clone());
                stopwatch.Stop();
                _readScope = Scope.Clone();
                ApplySchemas(file.Snapshot.Schema, target, stopwatch.Elapsed);
                StatusText = "Compared snapshot \"" + file.Snapshot.Name + "\" with " + TargetLabel;
            }
            catch (Exception exception)
            {
                StatusText = "Comparing the snapshot failed: " + exception.Message;
            }
        }

        private string DefaultSnapshotName()
        {
            string database = _sourceSchema == null ? "schema" : (_sourceSchema.DatabaseName ?? "schema");
            return database + "-" + DateTime.Now.ToString("yyyyMMdd-HHmm");
        }

        // -------------------------------------------------------------- history

        public void RefreshHistory()
        {
            HistoryEntries.Clear();
            try
            {
                foreach (ComparisonHistoryEntry entry in HistoryStore.Read(200))
                {
                    HistoryEntries.Add(entry);
                }
            }
            catch (Exception exception)
            {
                StatusText = "History could not be read: " + exception.Message;
            }
        }

        public void ClearHistory()
        {
            try
            {
                HistoryStore.Clear();
                RefreshHistory();
                StatusText = "History cleared.";
            }
            catch (Exception exception)
            {
                StatusText = "History could not be cleared: " + exception.Message;
            }
        }

        private void RecordSchemaHistory()
        {
            if (_result == null || _historyStore == null)
            {
                return;
            }

            AppendHistory(new ComparisonHistoryEntry
            {
                TimestampUtc = DateTime.UtcNow,
                Kind = HistoryKind.Schema,
                SourceLabel = SourceLabel,
                TargetLabel = TargetLabel,
                ObjectsCompared = _result.Differences.Count,
                ChangedObjects = _result.ChangeCount,
                StatementCount = Statements.Count,
                DestructiveCount = CountDestructive(Statements)
            });
        }

        private void RecordDataHistory()
        {
            if (_dataResult == null || _historyStore == null)
            {
                return;
            }

            AppendHistory(new ComparisonHistoryEntry
            {
                TimestampUtc = DateTime.UtcNow,
                Kind = HistoryKind.Data,
                SourceLabel = SourceLabel,
                TargetLabel = TargetLabel,
                ObjectsCompared = _dataResult.ComparedTableCount,
                RowChanges = _dataResult.TotalChanges,
                StatementCount = DataStatements.Count,
                DestructiveCount = CountDestructive(DataStatements),
                DurationMs = (long)_dataResult.Elapsed.TotalMilliseconds
            });
        }

        private void AppendHistory(ComparisonHistoryEntry entry)
        {
            try
            {
                HistoryStore.Append(entry);
            }
            catch (Exception)
            {
                // A read-only AppData folder must not break a comparison.
            }
        }

        private static int CountDestructive(IEnumerable<ScriptItemViewModel> statements)
        {
            int count = 0;
            foreach (ScriptItemViewModel item in statements)
            {
                if (item.Statement.IsDestructive)
                {
                    count++;
                }
            }

            return count;
        }

        // --------------------------------------------------------------- report

        /// <summary>Writes the report for the active tab; .csv gives Excel a file it opens directly.</summary>
        public string ExportReport(string path, bool includeScript)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            bool csv = path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
            var options = new HtmlReportOptions
            {
                Title = IsDataTab ? "Data comparison" : "Schema comparison",
                SourceLabel = SourceLabel,
                TargetLabel = TargetLabel,
                GeneratedUtc = DateTime.UtcNow,
                ScriptText = includeScript ? BuildActiveScriptText() : null,
                Note = ProductInfo.ReportFooter
            };

            if (IsDataTab)
            {
                if (_dataResult == null)
                {
                    StatusText = "Run the data comparison first.";
                    return null;
                }

                System.IO.File.WriteAllText(
                    path,
                    csv ? CsvReportBuilder.BuildDataCsv(_dataResult) : HtmlReportBuilder.BuildDataReport(_dataResult, options));
            }
            else
            {
                if (_result == null)
                {
                    StatusText = "Run the comparison first.";
                    return null;
                }

                System.IO.File.WriteAllText(
                    path,
                    csv ? CsvReportBuilder.BuildSchemaCsv(_result) : HtmlReportBuilder.BuildSchemaReport(_result, options));
            }

            StatusText = "Report saved to " + path;
            return path;
        }
    }
}
