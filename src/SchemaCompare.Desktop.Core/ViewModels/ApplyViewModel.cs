using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SchemaCompare.Core.History;
using SchemaCompare.Core.Script;
using SchemaCompare.Core.Sql;
using SchemaCompare.Data.SqlServer;
using SchemaCompare.Desktop.Mvvm;
using SchemaCompare.Desktop.Settings;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>
    /// The "Apply to target" screen: shows exactly what will run, takes a backup when asked, runs the
    /// statements in one transaction, writes a log and keeps the rollback script beside it.
    /// </summary>
    public sealed class ApplyViewModel : ObservableObject
    {
        private readonly List<ScriptStatement> _statements;
        private readonly string _targetConnectionString;
        private readonly SettingsService _settings;
        private readonly HistoryStore _history;
        private readonly HistoryKind _kind;
        private readonly SynchronizationContext _ui;
        private string _statusText = "Nothing has run yet.";
        private bool _isBusy;
        private bool _takeBackup;
        private string _backupFolder;
        private string _logPath;
        private string _rollbackScript;
        private ApplyResult _result;

        public ApplyViewModel(
            List<ScriptStatement> statements,
            string targetLabel,
            string targetConnectionString,
            string rollbackScript,
            SettingsService settings,
            HistoryStore history,
            HistoryKind kind)
        {
            _statements = statements ?? new List<ScriptStatement>();
            _targetConnectionString = targetConnectionString;
            _rollbackScript = rollbackScript;
            _settings = settings;
            _history = history;
            _kind = kind;
            _ui = SynchronizationContext.Current;
            TargetLabel = targetLabel;
            _takeBackup = settings == null || settings.Current.TakeBackupBeforeApply;
            _backupFolder = settings == null ? null : settings.Current.BackupFolder;

            var preview = new List<string>();
            for (int index = 0; index < _statements.Count && index < 5; index++)
            {
                preview.Add(_statements[index].Description);
            }

            PreviewLines = preview;
            PreviewMoreText = _statements.Count > preview.Count
                ? "+ " + (_statements.Count - preview.Count) + " more statement(s)"
                : string.Empty;

            Log = new ObservableCollection<ApplyLogEntry>();
            StartCommand = new AsyncRelayCommand(StartAsync, CanStart);
            CloseCommand = new RelayCommand(delegate { }, () => !IsBusy);
        }

        public string TargetLabel { get; private set; }

        public int StatementCount
        {
            get { return _statements.FindAll(statement => statement.IsSelected && !statement.IsManual).Count; }
        }

        /// <summary>The first few statements, in plain words, for the confirmation dialog.</summary>
        public IList<string> PreviewLines { get; private set; }

        public string PreviewMoreText { get; private set; }

        public string DestructiveNote
        {
            get
            {
                return DestructiveCount == 0
                    ? "Nothing here drops an object."
                    : DestructiveCount + " of these drop objects and cannot be undone by re-running the comparison.";
            }
        }

        public int DestructiveCount
        {
            get
            {
                int count = 0;
                foreach (ScriptStatement statement in _statements)
                {
                    if (statement.IsSelected && statement.IsDestructive)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public ObservableCollection<ApplyLogEntry> Log { get; private set; }

        public AsyncRelayCommand StartCommand { get; private set; }

        public RelayCommand CloseCommand { get; private set; }

        /// <summary>Raised when the run finished (successfully or not) so the window can refresh.</summary>
        public event EventHandler Finished;

        public bool TakeBackup
        {
            get { return _takeBackup; }
            set { SetProperty(ref _takeBackup, value); }
        }

        public string BackupFolder
        {
            get { return _backupFolder; }
            set { SetProperty(ref _backupFolder, value); }
        }

        public string LogPath
        {
            get { return _logPath; }
            private set { SetProperty(ref _logPath, value); }
        }

        public string RollbackScriptPath
        {
            get { return _rollbackScriptPath; }
            private set { SetProperty(ref _rollbackScriptPath, value); }
        }

        private string _rollbackScriptPath;

        public ApplyResult Result
        {
            get { return _result; }
        }

        public bool IsBusy
        {
            get { return _isBusy; }
            private set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    OnPropertyChanged("IsIdle");
                    OnPropertyChanged("CanApply");
                    StartCommand.RaiseCanExecuteChanged();
                    CloseCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public bool IsIdle
        {
            get { return !_isBusy; }
        }

        public bool CanApply
        {
            get { return !_isBusy && StatementCount > 0 && _result == null; }
        }

        public bool HasRun
        {
            get { return _result != null; }
        }

        public string StatusText
        {
            get { return _statusText; }
            private set { SetProperty(ref _statusText, value); }
        }

        private bool CanStart()
        {
            return CanApply;
        }

        private async Task StartAsync()
        {
            IsBusy = true;
            Log.Clear();
            StatusText = "Starting…";

            string backupMessage = null;
            if (TakeBackup)
            {
                StatusText = "Taking a backup of the target…";
                ConnectionTestResult backup = await Task.Run(delegate
                {
                    return SqlServerBackup.Backup(_targetConnectionString, BackupFolder, null);
                });

                if (!backup.Success)
                {
                    StatusText = "Backup failed, so nothing was applied. " + backup.Message
                        + " (The backup folder is on the SQL Server machine, not on this PC.)";
                    IsBusy = false;
                    return;
                }

                backupMessage = backup.Message;
            }

            StatusText = "Applying " + StatementCount + " statement(s)…";
            ApplyResult result = await Task.Run(delegate
            {
                var applier = new ScriptApplier(new SqlScriptExecutor(_targetConnectionString));
                applier.StatementCompleted += OnStatementCompleted;
                return applier.Apply(_statements);
            });

            _result = result;
            OnPropertyChanged("HasRun");
            OnPropertyChanged("CanApply");

            WriteLogFile(result, backupMessage);

            if (_settings != null)
            {
                _settings.Current.TakeBackupBeforeApply = TakeBackup;
                _settings.Current.BackupFolder = BackupFolder;
                _settings.Save();
            }

            if (result.Success)
            {
                StatusText = "Applied " + result.ExecutedCount + " statement(s) in "
                    + result.Elapsed.TotalSeconds.ToString("0.0") + " s.";
            }
            else if (result.RolledBack)
            {
                StatusText = "Failed and rolled back. The target database is unchanged. " + result.Error;
            }
            else
            {
                StatusText = "Failed. " + result.Error;
            }

            RecordHistory(result);
            IsBusy = false;

            EventHandler handler = Finished;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void OnStatementCompleted(object sender, ApplyLogEntry entry)
        {
            if (_ui != null)
            {
                _ui.Post(delegate { Log.Add(entry); }, null);
            }
            else
            {
                Log.Add(entry);
            }
        }

        private void WriteLogFile(ApplyResult result, string backupMessage)
        {
            try
            {
                if (!Directory.Exists(AppPaths.LogFolder))
                {
                    Directory.CreateDirectory(AppPaths.LogFolder);
                }

                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                LogPath = Path.Combine(AppPaths.LogFolder, "apply-" + stamp + ".log");
                var text = new StringBuilder();
                text.AppendLine("ICS SQL COMPARE apply log");
                text.AppendLine("When     : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                text.AppendLine("Target   : " + TargetLabel);
                text.AppendLine("Result   : " + (result.Success ? "success" : result.RolledBack ? "failed, rolled back" : "failed"));
                if (!string.IsNullOrEmpty(backupMessage))
                {
                    text.AppendLine("Backup   : " + backupMessage);
                }

                text.AppendLine("Elapsed  : " + result.Elapsed.TotalSeconds.ToString("0.0") + " s");
                if (!string.IsNullOrEmpty(result.Error))
                {
                    text.AppendLine("Error    : " + result.Error);
                }

                if (!string.IsNullOrEmpty(_rollbackScript))
                {
                    RollbackScriptPath = Path.Combine(AppPaths.LogFolder, "rollback-" + stamp + ".sql");
                    File.WriteAllText(RollbackScriptPath, _rollbackScript);
                    text.AppendLine("Rollback : " + RollbackScriptPath);
                }

                text.AppendLine();
                text.AppendLine("Statements");
                text.AppendLine("----------");
                foreach (ApplyLogEntry entry in result.Log)
                {
                    text.AppendLine(entry.ToString());
                }

                text.AppendLine();
                text.AppendLine("Script");
                text.AppendLine("------");
                foreach (ScriptStatement statement in _statements)
                {
                    if (!statement.IsSelected || statement.IsManual)
                    {
                        continue;
                    }

                    text.AppendLine("-- [" + statement.Order + "] " + statement.Description);
                    text.AppendLine(statement.Sql);
                    text.AppendLine("GO");
                }

                File.WriteAllText(LogPath, text.ToString());
            }
            catch (Exception exception)
            {
                StatusText += " (the log file could not be written: " + exception.Message + ")";
            }
        }

        private void RecordHistory(ApplyResult result)
        {
            if (_history == null)
            {
                return;
            }

            _history.Append(new ComparisonHistoryEntry
            {
                TimestampUtc = DateTime.UtcNow,
                Kind = _kind,
                TargetLabel = TargetLabel,
                Applied = true,
                AppliedStatements = result.ExecutedCount,
                AppliedSuccessfully = result.Success,
                StatementCount = StatementCount,
                DestructiveCount = DestructiveCount,
                DurationMs = (long)result.Elapsed.TotalMilliseconds,
                Notes = result.Success ? "applied" : (result.RolledBack ? "failed, rolled back" : "failed")
            });
        }
    }
}
