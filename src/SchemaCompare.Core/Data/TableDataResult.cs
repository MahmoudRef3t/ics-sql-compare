using System;
using System.Collections.Generic;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Data
{
    /// <summary>Everything the comparison found for one table.</summary>
    public sealed class TableDataResult
    {
        public TableDataResult(TableSchema table, DataKeyChoice keys)
        {
            Table = table;
            Keys = keys;
            Changes = new List<RowChange>();
        }

        public TableSchema Table { get; }

        public DataKeyChoice Keys { get; }

        public List<RowChange> Changes { get; }

        public int InsertCount { get; set; }

        public int UpdateCount { get; set; }

        public int DeleteCount { get; set; }

        public int RowsCompared { get; set; }

        /// <summary>True when the row cap was hit, so the counts are a lower bound.</summary>
        public bool IsTruncated { get; set; }

        /// <summary>True when the table could not be compared at all; SkipReason says why.</summary>
        public bool IsSkipped { get; set; }

        public string SkipReason { get; set; }

        /// <summary>Columns left out of the comparison, with the reason, for the UI to show.</summary>
        public List<string> Notes { get; } = new List<string>();

        public int ChangeCount
        {
            get { return InsertCount + UpdateCount + DeleteCount; }
        }

        public string FullName
        {
            get { return Table == null ? string.Empty : Table.FullName; }
        }

        public static TableDataResult Skipped(TableSchema table, DataKeyChoice keys, string reason)
        {
            var result = new TableDataResult(table, keys);
            result.IsSkipped = true;
            result.SkipReason = reason;
            return result;
        }
    }

    /// <summary>The whole data comparison across every table that was planned.</summary>
    public sealed class DataComparisonResult
    {
        public DataComparisonResult()
        {
            Tables = new List<TableDataResult>();
        }

        public List<TableDataResult> Tables { get; }

        public TimeSpan Elapsed { get; set; }

        public int TotalChanges
        {
            get
            {
                int total = 0;
                foreach (TableDataResult table in Tables)
                {
                    total += table.ChangeCount;
                }

                return total;
            }
        }

        public int ComparedTableCount
        {
            get
            {
                int count = 0;
                foreach (TableDataResult table in Tables)
                {
                    if (!table.IsSkipped)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int SkippedTableCount
        {
            get { return Tables.Count - ComparedTableCount; }
        }

        public bool HasChanges
        {
            get { return TotalChanges > 0; }
        }

        public string Summary
        {
            get
            {
                if (Tables.Count == 0)
                {
                    return "no tables to compare";
                }

                string text = TotalChanges + (TotalChanges == 1 ? " row differs" : " rows differ")
                    + " in " + ComparedTableCount + (ComparedTableCount == 1 ? " table" : " tables");
                if (SkippedTableCount > 0)
                {
                    text += ", " + SkippedTableCount + " skipped";
                }

                return text;
            }
        }
    }
}
