using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace SchemaCompare.Core.Compare
{
    /// <summary>
    /// Makes two versions of the same module comparable. SQL Server stores the text exactly as it
    /// was submitted, so line endings, trailing spaces, SET options and CREATE vs ALTER differ
    /// constantly even when the module behaves identically.
    /// </summary>
    public static class DefinitionNormalizer
    {
        private static readonly Regex SetOptionLine = new Regex(
            @"^\s*SET\s+(ANSI_NULLS|QUOTED_IDENTIFIER|ANSI_PADDING|ANSI_WARNINGS|ARITHABORT|CONCAT_NULL_YIELDS_NULL|NUMERIC_ROUNDABORT)\s+(ON|OFF)\s*;?\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex ModuleHeader = new Regex(
            @"^\s*(CREATE\s+OR\s+ALTER|CREATE|ALTER)\s+",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex WhitespaceRun = new Regex(@"[ \t\f\v]+", RegexOptions.CultureInvariant);

        public static string Normalize(string sql, ComparisonOptions options)
        {
            options = options ?? new ComparisonOptions();
            List<string> lines = DropLeadingComments(CleanLines(sql, options));
            string joined = string.Join(options.IgnoreWhitespace ? " " : "\n", lines);
            joined = ModuleHeader.Replace(joined, "CREATE ", 1);
            if (options.IgnoreCaseInDefinitions)
            {
                joined = joined.ToLowerInvariant();
            }

            return joined;
        }

        /// <summary>
        /// Drops the SET/GO noise and, when whitespace is ignored, collapses runs inside each line.
        /// Line breaks are kept here so the caller decides whether they matter.
        /// </summary>
        private static List<string> CleanLines(string sql, ComparisonOptions options)
        {
            var lines = new List<string>();
            if (string.IsNullOrWhiteSpace(sql))
            {
                return lines;
            }

            string[] rawLines = sql.Replace("\r\n", "\n").Replace('\r', '\n').Split(new[] { '\n' }, StringSplitOptions.None);
            foreach (string rawLine in rawLines)
            {
                string line = rawLine.TrimEnd();
                if (SetOptionLine.IsMatch(line))
                {
                    continue;
                }

                if (string.Equals(line.Trim(), "GO", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (options.IgnoreWhitespace)
                {
                    line = WhitespaceRun.Replace(line, " ").Trim();
                    if (line.Length == 0)
                    {
                        continue;
                    }
                }

                lines.Add(line);
            }

            return lines;
        }

        /// <summary>
        /// A module body often starts with a comment block ("-- customer list, 2024"). Those lines
        /// are documentation, not behaviour, and some tools re-emit them into the module text, so
        /// they are dropped before the comparison.
        /// </summary>
        private static List<string> DropLeadingComments(List<string> lines)
        {
            int first = 0;
            while (first < lines.Count && IsCommentLine(lines[first]))
            {
                first++;
            }

            return first == 0 ? lines : lines.GetRange(first, lines.Count - first);
        }

        private static bool IsCommentLine(string line)
        {
            string trimmed = (line ?? string.Empty).Trim();
            return trimmed.Length == 0
                || trimmed.StartsWith("--", StringComparison.Ordinal)
                || trimmed.StartsWith("/*", StringComparison.Ordinal);
        }

        /// <summary>
        /// Compares a scalar expression such as a default or computed column. Wrapping parentheses
        /// and whitespace are noise: (0), ((0)) and ( 0 ) are the same default.
        /// </summary>
        public static string NormalizeExpression(string expression, ComparisonOptions options)
        {
            options = options ?? new ComparisonOptions();
            if (string.IsNullOrWhiteSpace(expression))
            {
                return string.Empty;
            }

            string text = expression.Trim();
            while (IsWrappedInParentheses(text))
            {
                text = text.Substring(1, text.Length - 2).Trim();
            }

            text = WhitespaceRun.Replace(text, " ");
            if (options.IgnoreCaseInDefinitions)
            {
                text = text.ToLowerInvariant();
            }

            return text;
        }

        /// <summary>Number of lines that differ, used for the "14 lines differ" hint in the UI.</summary>
        public static int CountChangedLines(string source, string target, ComparisonOptions options)
        {
            List<string> left = CleanLines(source, options);
            List<string> right = CleanLines(target, options);
            int length = Math.Max(left.Count, right.Count);
            int changed = 0;
            for (int index = 0; index < length; index++)
            {
                string a = index < left.Count ? left[index] : null;
                string b = index < right.Count ? right[index] : null;
                if (!string.Equals(a, b, StringComparison.Ordinal))
                {
                    changed++;
                }
            }

            return changed;
        }

        private static bool IsWrappedInParentheses(string text)
        {
            if (text.Length < 2 || text[0] != '(' || text[text.Length - 1] != ')')
            {
                return false;
            }

            int depth = 0;
            for (int index = 0; index < text.Length; index++)
            {
                char current = text[index];
                if (current == '(')
                {
                    depth++;
                }
                else if (current == ')')
                {
                    depth--;
                    if (depth == 0 && index != text.Length - 1)
                    {
                        return false;
                    }
                }
            }

            return depth == 0;
        }

        /// <summary>Used by the snapshot writer so saved files are readable and diffable.</summary>
        public static string CollapseToSingleLine(string sql)
        {
            if (string.IsNullOrEmpty(sql))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(sql.Length);
            bool lastWasSpace = false;
            foreach (char current in sql)
            {
                bool isSpace = current == ' ' || current == '\t' || current == '\r' || current == '\n';
                if (isSpace)
                {
                    if (!lastWasSpace)
                    {
                        builder.Append(' ');
                    }
                }
                else
                {
                    builder.Append(current);
                }

                lastWasSpace = isSpace;
            }

            return builder.ToString().Trim();
        }
    }
}
