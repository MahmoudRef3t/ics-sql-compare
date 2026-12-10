using System.Collections.Generic;
using SchemaCompare.Core.Model;

namespace SchemaCompare.Core.Compare
{
    /// <summary>The full result of comparing two databases.</summary>
    public sealed class SchemaComparisonResult
    {
        public SchemaComparisonResult(DatabaseSchema source, DatabaseSchema target, List<ObjectDifference> differences)
        {
            Source = source;
            Target = target;
            Differences = differences ?? new List<ObjectDifference>();
        }

        public DatabaseSchema Source { get; }

        public DatabaseSchema Target { get; }

        public List<ObjectDifference> Differences { get; }

        public bool HasChanges
        {
            get
            {
                foreach (var difference in Differences)
                {
                    if (difference.Kind != DifferenceKind.Identical)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public int Count(DifferenceKind kind)
        {
            int count = 0;
            foreach (var difference in Differences)
            {
                if (difference.Kind == kind)
                {
                    count++;
                }
            }

            return count;
        }

        public int ChangeCount
        {
            get
            {
                int count = 0;
                foreach (var difference in Differences)
                {
                    if (difference.Kind != DifferenceKind.Identical)
                    {
                        count++;
                    }
                }

                return count;
            }
        }
    }
}
