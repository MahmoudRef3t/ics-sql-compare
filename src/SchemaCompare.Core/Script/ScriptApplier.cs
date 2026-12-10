using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace SchemaCompare.Core.Script
{
    /// <summary>One line of the apply log, also what the user sees in the progress list.</summary>
    public sealed class ApplyLogEntry
    {
        public int Order { get; set; }

        public string Description { get; set; }

        public string Sql { get; set; }

        public bool Success { get; set; }

        public string Message { get; set; }

        public long DurationMs { get; set; }

        public bool IsDestructive { get; set; }

        public override string ToString()
        {
            return (Success ? "OK   " : "FAIL ") + "#" + Order + " " + Description + (Message == null ? string.Empty : " — " + Message);
        }
    }

    /// <summary>What happened when the script was run against the target.</summary>
    public sealed class ApplyResult
    {
        public ApplyResult()
        {
            Log = new List<ApplyLogEntry>();
        }

        public List<ApplyLogEntry> Log { get; private set; }

        /// <summary>True only when every selected statement ran and the transaction committed.</summary>
        public bool Success { get; set; }

        /// <summary>True when an error stopped the run and everything was undone.</summary>
        public bool RolledBack { get; set; }

        public string Error { get; set; }

        public int ExecutedCount { get; set; }

        public TimeSpan Elapsed { get; set; }
    }

    /// <summary>
    /// Runs the selected statements inside one transaction and stops at the first error, undoing
    /// everything that already ran. That is the difference between "the script failed" and "the
    /// target database is now half migrated".
    /// </summary>
    public sealed class ScriptApplier
    {
        private readonly IScriptExecutor _executor;

        public ScriptApplier(IScriptExecutor executor)
        {
            if (executor == null)
            {
                throw new ArgumentNullException("executor");
            }

            _executor = executor;
        }

        /// <summary>Raised for every statement, so the window can show progress as it runs.</summary>
        public event EventHandler<ApplyLogEntry> StatementCompleted;

        public ApplyResult Apply(IEnumerable<ScriptStatement> statements)
        {
            var result = new ApplyResult();
            var stopwatch = Stopwatch.StartNew();
            bool begun = false;

            try
            {
                _executor.Begin();
                begun = true;

                foreach (ScriptStatement statement in statements)
                {
                    if (statement == null || !statement.IsSelected || statement.IsManual)
                    {
                        continue;
                    }

                    var entry = new ApplyLogEntry
                    {
                        Order = statement.Order,
                        Description = statement.Description,
                        Sql = statement.Sql,
                        IsDestructive = statement.IsDestructive
                    };

                    var statementWatch = Stopwatch.StartNew();
                    try
                    {
                        _executor.Execute(statement.Sql);
                        statementWatch.Stop();
                        entry.Success = true;
                        entry.DurationMs = statementWatch.ElapsedMilliseconds;
                        result.ExecutedCount++;
                    }
                    catch (Exception exception)
                    {
                        statementWatch.Stop();
                        entry.Success = false;
                        entry.DurationMs = statementWatch.ElapsedMilliseconds;
                        entry.Message = Describe(exception);
                        result.Log.Add(entry);
                        Raise(entry);

                        result.Error = "Statement #" + statement.Order + " (" + statement.Description + ") failed: " + entry.Message;
                        _executor.Rollback();
                        result.RolledBack = true;
                        stopwatch.Stop();
                        result.Elapsed = stopwatch.Elapsed;
                        result.Success = false;
                        return result;
                    }

                    result.Log.Add(entry);
                    Raise(entry);
                }

                _executor.Commit();
                stopwatch.Stop();
                result.Elapsed = stopwatch.Elapsed;
                result.Success = true;
                return result;
            }
            catch (Exception exception)
            {
                stopwatch.Stop();
                result.Elapsed = stopwatch.Elapsed;
                result.Success = false;
                result.Error = Describe(exception);
                if (begun)
                {
                    try
                    {
                        _executor.Rollback();
                        result.RolledBack = true;
                    }
                    catch (Exception rollbackError)
                    {
                        result.Error += " The rollback itself failed: " + Describe(rollbackError);
                    }
                }

                return result;
            }
            finally
            {
                try
                {
                    _executor.End();
                }
                catch (Exception)
                {
                    // Closing the connection must not hide the real error.
                }
            }
        }

        private void Raise(ApplyLogEntry entry)
        {
            EventHandler<ApplyLogEntry> handler = StatementCompleted;
            if (handler != null)
            {
                handler(this, entry);
            }
        }

        private static string Describe(Exception exception)
        {
            var sqlException = exception as System.Data.Common.DbException;
            return sqlException != null ? sqlException.Message : exception.Message;
        }
    }
}
