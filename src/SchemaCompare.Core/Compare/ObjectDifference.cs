using System.Collections.Generic;
using System.Text;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Compare
{
    public enum DifferenceKind
    {
        Identical = 0,
        SourceOnly = 1,
        TargetOnly = 2,
        Modified = 3
    }

    /// <summary>The comparison result for a single object.</summary>
    public sealed class ObjectDifference
    {
        public ObjectKey Key { get; set; }

        public string ObjectTypeLabel { get; set; }

        public DifferenceKind Kind { get; set; }

        public List<ChangeDetail> Details { get; set; } = new List<ChangeDetail>();

        public int ChangeCount
        {
            get { return Details.Count; }
        }

        public bool HasManualWork
        {
            get
            {
                foreach (var detail in Details)
                {
                    if (detail.RequiresManualIntervention)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Short line for the object list, e.g. "3 columns changed, 1 index missing".</summary>
        public string Summary
        {
            get
            {
                if (Kind == DifferenceKind.Identical)
                {
                    return "identical";
                }

                if (Kind == DifferenceKind.SourceOnly)
                {
                    return "exists only in source";
                }

                if (Kind == DifferenceKind.TargetOnly)
                {
                    return "exists only in target";
                }

                int columns = 0;
                int indexes = 0;
                int keys = 0;
                int checks = 0;
                int definition = 0;
                foreach (var detail in Details)
                {
                    switch (detail.Scope)
                    {
                        case ChangeScope.Column:
                            columns++;
                            break;
                        case ChangeScope.Index:
                            indexes++;
                            break;
                        case ChangeScope.ForeignKey:
                            keys++;
                            break;
                        case ChangeScope.CheckConstraint:
                            checks++;
                            break;
                        case ChangeScope.Definition:
                            definition++;
                            break;
                    }
                }

                var builder = new StringBuilder();
                AppendCount(builder, columns, "column");
                AppendCount(builder, indexes, "index");
                AppendCount(builder, keys, "foreign key");
                AppendCount(builder, checks, "check constraint");
                if (definition > 0)
                {
                    AppendPart(builder, "definition differs");
                }

                if (builder.Length == 0)
                {
                    AppendPart(builder, Details.Count + " change(s)");
                }

                return builder.ToString();
            }
        }

        private static void AppendCount(StringBuilder builder, int count, string noun)
        {
            if (count == 0)
            {
                return;
            }

            AppendPart(builder, count + " " + noun + (count == 1 ? string.Empty : "s"));
        }

        private static void AppendPart(StringBuilder builder, string text)
        {
            if (builder.Length > 0)
            {
                builder.Append(" · ");
            }

            builder.Append(text);
        }

        public override string ToString()
        {
            return Kind + " " + Key.FullName + " (" + Summary + ")";
        }
    }
}
