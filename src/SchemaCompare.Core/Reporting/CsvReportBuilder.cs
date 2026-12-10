using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Data;

namespace SchemaCompare.Core.Reporting
{
    /// <summary>Plain CSV that Excel opens without any conversion step (BOM + quoted fields).</summary>
    public static class CsvReportBuilder
    {
        public static string BuildSchemaCsv(SchemaComparisonResult result)
        {
            var csv = new StringBuilder();
            csv.AppendLine("Change,Type,Object,Scope,Property,Source value,Target value,Note");
            foreach (ObjectDifference difference in result.Differences)
            {
                if (difference.Kind == DifferenceKind.Identical)
                {
                    continue;
                }

                if (difference.Details.Count == 0)
                {
                    csv.AppendLine(Row(difference.Kind.ToString(), difference.ObjectTypeLabel, difference.Key.FullName, string.Empty, string.Empty, string.Empty, string.Empty, "whole object"));
                    continue;
                }

                foreach (ChangeDetail detail in difference.Details)
                {
                    csv.AppendLine(Row(
                        difference.Kind.ToString(),
                        difference.ObjectTypeLabel,
                        difference.Key.FullName,
                        detail.Scope.ToString(),
                        detail.Property,
                        detail.SourceValue,
                        detail.TargetValue,
                        detail.Note));
                }
            }

            return csv.ToString();
        }

        public static string BuildDataCsv(DataComparisonResult result)
        {
            var csv = new StringBuilder();
            csv.AppendLine("Table,Change,Key,Columns");
            foreach (TableDataResult table in result.Tables)
            {
                if (table.IsSkipped)
                {
                    csv.AppendLine(Row(table.FullName, "skipped", string.Empty, table.SkipReason));
                    continue;
                }

                foreach (RowChange change in table.Changes)
                {
                    var values = new List<string>();
                    foreach (ColumnValue value in change.Values)
                    {
                        values.Add(value.ToString());
                    }

                    csv.AppendLine(Row(table.FullName, change.Kind.ToString(), change.KeyText, string.Join("; ", values.ToArray())));
                }
            }

            return csv.ToString();
        }

        private static string Row(params string[] cells)
        {
            var builder = new StringBuilder();
            for (int index = 0; index < cells.Length; index++)
            {
                if (index > 0)
                {
                    builder.Append(',');
                }

                builder.Append(Quote(cells[index]));
            }

            return builder.ToString();
        }

        private static string Quote(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return "\"" + value.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
        }

        public static string FormatNumber(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
