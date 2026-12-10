using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SchemaCompare.Core.Script
{
    /// <summary>Renders the statement list as a .sql file a developer can read and edit.</summary>
    public static class SyncScriptRenderer
    {
        public static string Render(
            IEnumerable<ScriptStatement> statements,
            SyncScriptOptions options,
            string sourceLabel,
            string targetLabel,
            DateTime generatedUtc,
            string title = null)
        {
            options = options ?? new SyncScriptOptions();
            var builder = new StringBuilder();
            var selected = new List<ScriptStatement>();
            int destructive = 0;
            int manual = 0;

            foreach (ScriptStatement statement in statements)
            {
                if (!statement.IsSelected)
                {
                    continue;
                }

                selected.Add(statement);
                if (statement.IsDestructive)
                {
                    destructive++;
                }

                if (statement.IsManual)
                {
                    manual++;
                }
            }

            builder.AppendLine("-- ============================================================");
            builder.AppendLine("-- ICS SQL COMPARE 1.0 - " + (string.IsNullOrEmpty(title) ? "sync script" : title));
            builder.AppendLine("-- Source  : " + (sourceLabel ?? string.Empty));
            builder.AppendLine("-- Target  : " + (targetLabel ?? string.Empty));
            builder.AppendLine("-- Created : " + generatedUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC");
            builder.AppendLine("-- Statements: " + selected.Count + " (" + destructive + " destructive, " + manual + " manual)");
            if (!string.IsNullOrEmpty(options.HeaderComment))
            {
                builder.AppendLine("-- Note: " + options.HeaderComment);
            }

            builder.AppendLine("-- Review every line before running. DROP statements destroy data.");
            builder.AppendLine("-- ============================================================");
            builder.AppendLine("SET NOCOUNT ON;");
            builder.AppendLine("SET XACT_ABORT ON;");
            AppendGo(builder, options);

            if (options.WrapInTransaction && selected.Count > 0)
            {
                builder.AppendLine("BEGIN TRANSACTION;");
                AppendGo(builder, options);
            }

            foreach (ScriptStatement statement in selected)
            {
                builder.AppendLine();
                builder.AppendLine("-- [" + statement.Order + "] " + statement.Description + (statement.IsDestructive ? "   (DESTRUCTIVE)" : string.Empty));

                // SQL Server stores a module's text from the first comment in its batch, so a header
                // comment written above a CREATE PROCEDURE would end up inside the module body and
                // show up as a difference on the next comparison. Modules therefore start their own
                // batch, after the comment.
                if (statement.Phase == ExecutionPhase.CreateOrAlterProgrammableObjects && options.IncludeGoBatches)
                {
                    AppendGo(builder, options);
                }

                builder.AppendLine(statement.Sql);
                AppendGo(builder, options);
            }

            if (options.WrapInTransaction && selected.Count > 0)
            {
                builder.AppendLine("COMMIT TRANSACTION;");
                AppendGo(builder, options);
            }

            return builder.ToString();
        }

        private static void AppendGo(StringBuilder builder, SyncScriptOptions options)
        {
            if (options.IncludeGoBatches)
            {
                builder.AppendLine("GO");
            }
        }
    }
}
