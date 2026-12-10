using System;
using System.IO;
using System.Text;
using Microsoft.Data.SqlClient;
using SchemaCompare.Desktop.Settings;

namespace SchemaCompare.Desktop.ViewModels
{
    /// <summary>
    /// Failures are shown twice: one short line the user can read at a glance, and the whole message
    /// under it (with a copy in the log folder) for the day it needs to be sent on to someone.
    /// </summary>
    public sealed partial class MainViewModel
    {
        private string _statusDetail = string.Empty;
        private bool _hasStatusDetail;

        /// <summary>The full text of the last failure, shown under the status line and in its tooltip.</summary>
        public string StatusDetail
        {
            get { return _statusDetail; }
            private set
            {
                if (SetProperty(ref _statusDetail, value))
                {
                    OnPropertyChanged("StatusToolTip");
                }
            }
        }

        public bool HasStatusDetail
        {
            get { return _hasStatusDetail; }
            private set
            {
                if (SetProperty(ref _hasStatusDetail, value))
                {
                    OnPropertyChanged("StatusToolTip");
                }
            }
        }

        /// <summary>What the status bar shows on hover: the whole story, not the clipped line.</summary>
        public string StatusToolTip
        {
            get { return HasStatusDetail ? StatusDetail : StatusText; }
        }

        /// <summary>Records a failure in the status bar, keeps the full text, and writes it to the log.</summary>
        private void ReportFailure(string prefix, Exception exception)
        {
            if (exception == null)
            {
                return;
            }

            StatusText = prefix + ": " + DescribeFailure(exception);
            string logPath = TryWriteErrorLog(prefix, exception);
            StatusDetail = string.IsNullOrEmpty(logPath)
                ? exception.Message
                : exception.Message + "   (full details: " + logPath + ")";
            HasStatusDetail = true;
            OnPropertyChanged("ListEmptyTitle");
            OnPropertyChanged("ListEmptyText");
            OnPropertyChanged("IsListEmpty");
        }

        /// <summary>One readable sentence for the status line; the rest stays in the detail line.</summary>
        private static string DescribeFailure(Exception exception)
        {
            var sql = exception as SqlException;
            if (sql != null)
            {
                switch (sql.Number)
                {
                    case 1934:
                        return "SQL Server rejected the query because this database needs specific SET options. The full message is in the log.";
                    case 18456:
                        return "the login was rejected by the server.";
                    case 4060:
                        return "the database could not be opened.";
                    case 229:
                        return "permission was denied on an object.";
                    case 208:
                        return "an object no longer exists on the server.";
                    case -2:
                        return "the query timed out.";
                }
            }

            if (exception is TimeoutException)
            {
                return "the server took too long to answer.";
            }

            string message = (exception.Message ?? string.Empty).Trim();
            int stop = message.IndexOf(" at ", StringComparison.OrdinalIgnoreCase);
            if (stop > 20)
            {
                message = message.Substring(0, stop).Trim();
            }

            return message.Length == 0 ? "unknown error." : message;
        }

        /// <summary>Writes the whole exception to the log folder. Returns the path, or null.</summary>
        private string TryWriteErrorLog(string prefix, Exception exception)
        {
            try
            {
                if (!Directory.Exists(AppPaths.LogFolder))
                {
                    Directory.CreateDirectory(AppPaths.LogFolder);
                }

                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string path = Path.Combine(AppPaths.LogFolder, "error-" + stamp + ".log");
                var text = new StringBuilder();
                text.AppendLine("ICS SQL COMPARE " + typeof(MainViewModel).Assembly.GetName().Version);
                text.AppendLine("When:    " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                text.AppendLine("What:    " + prefix);
                text.AppendLine("Source:  " + SourceLabel);
                text.AppendLine("Target:  " + TargetLabel);
                text.AppendLine();
                text.AppendLine(exception.ToString());
                File.WriteAllText(path, text.ToString(), Encoding.UTF8);
                return path;
            }
            catch (Exception)
            {
                // Logging must never be the reason a comparison fails.
                return null;
            }
        }
    }
}
