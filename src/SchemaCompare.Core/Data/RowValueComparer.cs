using System;
using System.Collections.Generic;
using System.Globalization;

namespace SchemaCompare.Core.Data
{
    /// <summary>
    /// Compares values that came back from two different servers. ADO.NET may hand back an int on
    /// one side and a decimal on the other for the same column, so numbers are compared as numbers
    /// rather than by their .NET type. Strings compare case sensitively for equality, because a
    /// change in case is still a change a developer wants to see.
    /// </summary>
    public static class RowValueComparer
    {
        public static bool IsNull(object value)
        {
            return value == null || value is DBNull;
        }

        public static bool AreEqual(object left, object right)
        {
            if (IsNull(left) && IsNull(right))
            {
                return true;
            }

            if (IsNull(left) || IsNull(right))
            {
                return false;
            }

            var leftBytes = left as byte[];
            var rightBytes = right as byte[];
            if (leftBytes != null && rightBytes != null)
            {
                if (leftBytes.Length != rightBytes.Length)
                {
                    return false;
                }

                for (int i = 0; i < leftBytes.Length; i++)
                {
                    if (leftBytes[i] != rightBytes[i])
                    {
                        return false;
                    }
                }

                return true;
            }

            if (IsNumeric(left) && IsNumeric(right))
            {
                return CompareNumbers(left, right) == 0;
            }

            if (left is string && right is string)
            {
                return string.Equals((string)left, (string)right, StringComparison.Ordinal);
            }

            if (left is DateTime && right is DateTime)
            {
                return ((DateTime)left).Ticks == ((DateTime)right).Ticks;
            }

            if (left is Guid && right is Guid)
            {
                return ((Guid)left).Equals((Guid)right);
            }

            if (left is bool && right is bool)
            {
                return (bool)left == (bool)right;
            }

            if (left is DateTimeOffset && right is DateTimeOffset)
            {
                return ((DateTimeOffset)left).Equals((DateTimeOffset)right);
            }

            if (left is TimeSpan && right is TimeSpan)
            {
                return ((TimeSpan)left).Equals((TimeSpan)right);
            }

            return string.Equals(
                Convert.ToString(left, CultureInfo.InvariantCulture),
                Convert.ToString(right, CultureInfo.InvariantCulture),
                StringComparison.Ordinal);
        }

        /// <summary>
        /// Orders two key values the same way on both sides. Nulls sort first; strings sort
        /// case-insensitively first (matching the usual SQL Server collation) with a case-sensitive
        /// tie break so the order is still total.
        /// </summary>
        public static int Compare(object left, object right)
        {
            if (IsNull(left) && IsNull(right))
            {
                return 0;
            }

            if (IsNull(left))
            {
                return -1;
            }

            if (IsNull(right))
            {
                return 1;
            }

            if (left is string && right is string)
            {
                int insensitive = string.Compare((string)left, (string)right, StringComparison.OrdinalIgnoreCase);
                if (insensitive != 0)
                {
                    return insensitive;
                }

                return string.CompareOrdinal((string)left, (string)right);
            }

            if (IsNumeric(left) && IsNumeric(right))
            {
                return CompareNumbers(left, right);
            }

            if (left is Guid && right is Guid)
            {
                return ((Guid)left).CompareTo((Guid)right);
            }

            if (left is DateTime && right is DateTime)
            {
                return ((DateTime)left).CompareTo((DateTime)right);
            }

            if (left is DateTimeOffset && right is DateTimeOffset)
            {
                DateTimeOffset leftOffset = (DateTimeOffset)left;
                DateTimeOffset rightOffset = (DateTimeOffset)right;
                int byUtc = leftOffset.UtcDateTime.CompareTo(rightOffset.UtcDateTime);
                if (byUtc != 0)
                {
                    return byUtc;
                }

                return leftOffset.Offset.CompareTo(rightOffset.Offset);
            }

            if (left is bool && right is bool)
            {
                return ((bool)left).CompareTo((bool)right);
            }

            if (left is TimeSpan && right is TimeSpan)
            {
                return ((TimeSpan)left).CompareTo((TimeSpan)right);
            }

            var leftBytes = left as byte[];
            var rightBytes = right as byte[];
            if (leftBytes != null && rightBytes != null)
            {
                int shared = Math.Min(leftBytes.Length, rightBytes.Length);
                for (int i = 0; i < shared; i++)
                {
                    if (leftBytes[i] != rightBytes[i])
                    {
                        return leftBytes[i].CompareTo(rightBytes[i]);
                    }
                }

                return leftBytes.Length.CompareTo(rightBytes.Length);
            }

            return string.Compare(
                Convert.ToString(left, CultureInfo.InvariantCulture),
                Convert.ToString(right, CultureInfo.InvariantCulture),
                StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsNumeric(object value)
        {
            return value is byte || value is sbyte
                || value is short || value is ushort
                || value is int || value is uint
                || value is long || value is ulong
                || value is decimal || value is float || value is double;
        }

        private static int CompareNumbers(object left, object right)
        {
            if (left is float || left is double || right is float || right is double)
            {
                double leftDouble = Convert.ToDouble(left, CultureInfo.InvariantCulture);
                double rightDouble = Convert.ToDouble(right, CultureInfo.InvariantCulture);
                if (double.IsNaN(leftDouble) || double.IsNaN(rightDouble))
                {
                    return double.IsNaN(leftDouble) == double.IsNaN(rightDouble) ? 0 : (double.IsNaN(leftDouble) ? -1 : 1);
                }

                return leftDouble.CompareTo(rightDouble);
            }

            decimal leftDecimal = Convert.ToDecimal(left, CultureInfo.InvariantCulture);
            decimal rightDecimal = Convert.ToDecimal(right, CultureInfo.InvariantCulture);
            return leftDecimal.CompareTo(rightDecimal);
        }
    }
}
