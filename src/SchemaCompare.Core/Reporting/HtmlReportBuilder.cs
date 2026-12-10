using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Data;

namespace SchemaCompare.Core.Reporting
{
    public sealed class HtmlReportOptions
    {
        public string Title { get; set; } = "Schema comparison";

        public string SourceLabel { get; set; }

        public string TargetLabel { get; set; }

        public DateTime GeneratedUtc { get; set; } = DateTime.UtcNow;

        public string ScriptText { get; set; }

        public string Note { get; set; }
    }

    /// <summary>
    /// Builds one self-contained HTML file: no external CSS, no scripts, no fonts to download, so it
    /// opens on any machine and can be attached to an email or a ticket as is.
    /// </summary>
    public static class HtmlReportBuilder
    {
        public static string BuildSchemaReport(SchemaComparisonResult result, HtmlReportOptions options)
        {
            if (result == null)
            {
                throw new ArgumentNullException("result");
            }

            options = options ?? new HtmlReportOptions();
            var html = new StringBuilder();
            Begin(html, options);

            int sourceOnly = result.Count(DifferenceKind.SourceOnly);
            int targetOnly = result.Count(DifferenceKind.TargetOnly);
            int modified = result.Count(DifferenceKind.Modified);
            int objects = result.Source.Tables.Count + result.Source.ProgrammableObjects.Count
                + result.Source.Sequences.Count + result.Source.Synonyms.Count;

            html.Append("<div class=\"cards\">");
            Card(html, "Objects compared", objects.ToString(CultureInfo.InvariantCulture), null);
            Card(html, "Changed", result.ChangeCount.ToString(CultureInfo.InvariantCulture), result.ChangeCount == 0 ? "ok" : "warn");
            Card(html, "Source only", sourceOnly.ToString(CultureInfo.InvariantCulture), null);
            Card(html, "Target only", targetOnly.ToString(CultureInfo.InvariantCulture), null);
            Card(html, "Modified", modified.ToString(CultureInfo.InvariantCulture), null);
            html.Append("</div>");

            if (result.ChangeCount == 0)
            {
                html.Append("<p class=\"empty\">The two databases are identical. Nothing to script.</p>");
            }
            else
            {
                html.Append("<h2>Differences</h2>");
                html.Append("<table><thead><tr><th style=\"width:110px\">Change</th><th style=\"width:150px\">Type</th>")
                    .Append("<th style=\"width:260px\">Object</th><th>Details</th></tr></thead><tbody>");

                foreach (ObjectDifference difference in result.Differences)
                {
                    if (difference.Kind == DifferenceKind.Identical)
                    {
                        continue;
                    }

                    html.Append("<tr class=\"").Append(CssClass(difference.Kind)).Append("\">");
                    html.Append("<td><span class=\"tag\">").Append(Escape(difference.Kind.ToString())).Append("</span></td>");
                    html.Append("<td>").Append(Escape(difference.ObjectTypeLabel)).Append("</td>");
                    html.Append("<td class=\"mono\">").Append(Escape(difference.Key.FullName)).Append("</td><td>");

                    if (difference.Details.Count == 0)
                    {
                        html.Append("<span class=\"muted\">whole object</span>");
                    }
                    else
                    {
                        html.Append("<ul class=\"details\">");
                        foreach (ChangeDetail detail in difference.Details)
                        {
                            html.Append("<li>");
                            html.Append("<b>").Append(Escape(detail.Property ?? detail.Scope.ToString())).Append("</b>");
                            if (!string.IsNullOrEmpty(detail.Name))
                            {
                                html.Append(" <span class=\"mono\">").Append(Escape(detail.Name)).Append("</span>");
                            }

                            if (!string.IsNullOrEmpty(detail.SourceValue) || !string.IsNullOrEmpty(detail.TargetValue))
                            {
                                html.Append(" <span class=\"from\">").Append(Escape(detail.SourceValue)).Append("</span>");
                                html.Append(" <span class=\"arrow\">&rarr;</span> ");
                                html.Append("<span class=\"to\">").Append(Escape(detail.TargetValue)).Append("</span>");
                            }

                            if (!string.IsNullOrEmpty(detail.Note))
                            {
                                html.Append(" <span class=\"muted\">(").Append(Escape(detail.Note)).Append(")</span>");
                            }

                            if (detail.RequiresManualIntervention)
                            {
                                html.Append(" <span class=\"manual\">manual step needed</span>");
                            }

                            html.Append("</li>");
                        }

                        html.Append("</ul>");
                    }

                    html.Append("</td></tr>");
                }

                html.Append("</tbody></table>");
            }

            AppendScript(html, options);
            End(html);
            return html.ToString();
        }

        public static string BuildDataReport(DataComparisonResult result, HtmlReportOptions options)
        {
            if (result == null)
            {
                throw new ArgumentNullException("result");
            }

            options = options ?? new HtmlReportOptions();
            var html = new StringBuilder();
            Begin(html, options);

            html.Append("<div class=\"cards\">");
            Card(html, "Tables compared", result.ComparedTableCount.ToString(CultureInfo.InvariantCulture), null);
            Card(html, "Row changes", result.TotalChanges.ToString(CultureInfo.InvariantCulture), result.TotalChanges == 0 ? "ok" : "warn");
            Card(html, "Tables skipped", result.SkippedTableCount.ToString(CultureInfo.InvariantCulture), null);
            Card(html, "Elapsed", result.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s", null);
            html.Append("</div>");

            html.Append("<h2>Tables</h2>");
            html.Append("<table><thead><tr><th style=\"width:280px\">Table</th><th style=\"width:70px\">Insert</th>")
                .Append("<th style=\"width:70px\">Update</th><th style=\"width:70px\">Delete</th><th>Notes</th></tr></thead><tbody>");

            foreach (TableDataResult table in result.Tables)
            {
                html.Append("<tr>");
                html.Append("<td class=\"mono\">").Append(Escape(table.FullName)).Append("</td>");
                html.Append("<td>").Append(table.InsertCount).Append("</td>");
                html.Append("<td>").Append(table.UpdateCount).Append("</td>");
                html.Append("<td>").Append(table.DeleteCount).Append("</td>");
                html.Append("<td class=\"muted\">");
                if (table.IsSkipped)
                {
                    html.Append("skipped: ").Append(Escape(table.SkipReason));
                }
                else
                {
                    html.Append(Escape(table.Keys == null ? string.Empty : "key: " + table.Keys.KeyText));
                    foreach (string note in table.Notes)
                    {
                        html.Append("<br/>").Append(Escape(note));
                    }
                }

                html.Append("</td></tr>");
            }

            html.Append("</tbody></table>");

            List<TableDataResult> changed = result.Tables.FindAll(table => table.ChangeCount > 0);
            if (changed.Count > 0)
            {
                html.Append("<h2>Rows that differ</h2>");
                foreach (TableDataResult table in changed)
                {
                    html.Append("<h3 class=\"mono\">").Append(Escape(table.FullName)).Append("</h3>");
                    html.Append("<table><thead><tr><th style=\"width:80px\">Change</th><th style=\"width:300px\">Key</th>")
                        .Append("<th>Columns</th></tr></thead><tbody>");
                    int shown = 0;
                    foreach (RowChange change in table.Changes)
                    {
                        if (shown++ >= 500)
                        {
                            html.Append("<tr><td colspan=\"3\" class=\"muted\">… ").Append(table.Changes.Count - 500)
                                .Append(" more rows are in the script</td></tr>");
                            break;
                        }

                        html.Append("<tr><td><span class=\"tag\">").Append(Escape(change.Kind.ToString())).Append("</span></td>");
                        html.Append("<td class=\"mono\">").Append(Escape(change.KeyText)).Append("</td><td class=\"mono small\">");
                        for (int index = 0; index < change.Values.Count; index++)
                        {
                            if (index > 0)
                            {
                                html.Append(", ");
                            }

                            html.Append(Escape(change.Values[index].ToString()));
                        }

                        html.Append("</td></tr>");
                    }

                    html.Append("</tbody></table>");
                }
            }

            AppendScript(html, options);
            End(html);
            return html.ToString();
        }

        private static void AppendScript(StringBuilder html, HtmlReportOptions options)
        {
            if (string.IsNullOrWhiteSpace(options.ScriptText))
            {
                return;
            }

            html.Append("<h2>Generated script</h2>");
            html.Append("<pre class=\"script\">").Append(Escape(options.ScriptText)).Append("</pre>");
        }

        private static void Begin(StringBuilder html, HtmlReportOptions options)
        {
            html.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"/>");
            html.Append("<title>").Append(Escape(options.Title)).Append("</title>");
            html.Append("<style>");
            html.Append("body{font-family:'Segoe UI',Arial,sans-serif;margin:0;padding:28px;background:#f6f7f9;color:#1c2333}");
            html.Append("h1{font-size:20px;margin:0 0 4px}h2{font-size:15px;margin:26px 0 8px}h3{font-size:13px;margin:16px 0 6px}");
            html.Append(".sub{color:#5b6478;font-size:12px;margin-bottom:18px}");
            html.Append(".cards{display:flex;gap:10px;flex-wrap:wrap;margin:16px 0 6px}");
            html.Append(".card{background:#fff;border:1px solid #e2e5ec;border-radius:10px;padding:10px 16px;min-width:130px}");
            html.Append(".card b{display:block;font-size:20px;margin-top:2px}.card span{font-size:11px;color:#5b6478;text-transform:uppercase;letter-spacing:.04em}");
            html.Append(".card.ok b{color:#12805c}.card.warn b{color:#b35309}");
            html.Append("table{border-collapse:collapse;width:100%;background:#fff;border:1px solid #e2e5ec;border-radius:10px;overflow:hidden}");
            html.Append("th{background:#eef1f6;text-align:left;font-size:11px;text-transform:uppercase;letter-spacing:.04em;color:#5b6478;padding:8px 10px}");
            html.Append("td{padding:8px 10px;border-top:1px solid #eef1f6;font-size:12.5px;vertical-align:top}");
            html.Append(".mono{font-family:Consolas,'Courier New',monospace}.small{font-size:11.5px}");
            html.Append(".muted{color:#6b7488}.tag{background:#eef1f6;border-radius:5px;padding:2px 7px;font-size:11px}");
            html.Append("tr.sourceonly .tag{background:#e3f6ee;color:#12805c}tr.targetonly .tag{background:#fdeaea;color:#a4232a}");
            html.Append("tr.modified .tag{background:#fdf1e0;color:#b35309}");
            html.Append(".details{margin:0;padding-left:16px}.from{color:#12805c}.to{color:#a4232a}.arrow{color:#8a92a6}");
            html.Append(".manual{background:#fdeaea;color:#a4232a;border-radius:5px;padding:1px 6px;font-size:11px}");
            html.Append(".empty{background:#e3f6ee;border:1px solid #bfe6d5;color:#12805c;padding:12px 16px;border-radius:10px}");
            html.Append("pre.script{background:#111726;color:#dfe4ee;padding:14px;border-radius:10px;overflow:auto;font-size:11.5px;line-height:1.45}");
            html.Append("@media print{body{background:#fff;padding:0}pre.script{white-space:pre-wrap}}");
            html.Append("</style></head><body>");
            html.Append("<h1>ICS SQL COMPARE &mdash; ").Append(Escape(options.Title)).Append("</h1>");
            html.Append("<div class=\"sub\">Source: <b>").Append(Escape(options.SourceLabel ?? "(not set)"))
                .Append("</b> &nbsp;&rarr;&nbsp; Target: <b>").Append(Escape(options.TargetLabel ?? "(not set)"))
                .Append("</b> &nbsp;·&nbsp; Generated ").Append(options.GeneratedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
                .Append("</div>");
            if (!string.IsNullOrEmpty(options.Note))
            {
                html.Append("<div class=\"sub\">").Append(Escape(options.Note)).Append("</div>");
            }
        }

        private static void End(StringBuilder html)
        {
            html.Append("</body></html>");
        }

        private static void Card(StringBuilder html, string label, string value, string style)
        {
            html.Append("<div class=\"card").Append(string.IsNullOrEmpty(style) ? string.Empty : " " + style).Append("\">");
            html.Append("<span>").Append(Escape(label)).Append("</span><b>").Append(Escape(value)).Append("</b></div>");
        }

        private static string CssClass(DifferenceKind kind)
        {
            switch (kind)
            {
                case DifferenceKind.SourceOnly:
                    return "sourceonly";
                case DifferenceKind.TargetOnly:
                    return "targetonly";
                case DifferenceKind.Modified:
                    return "modified";
                default:
                    return "identical";
            }
        }

        internal static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;");
        }
    }
}
