using System;
using System.Collections.Generic;
using System.Globalization;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Demo;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Script;
using SchemaCompare.Data.SqlServer;

namespace SchemaCompare.Cli
{
    /// <summary>
    /// Headless entry point: compare two databases, print the differences, and write the sync
    /// script to a file. Also runs a self-contained demo so the engine can be exercised with no
    /// SQL Server at all.
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            if (args.Length == 0 || args[0] == "--help" || args[0] == "-h")
            {
                PrintUsage();
                return args.Length == 0 ? 1 : 0;
            }

            if (args[0] == "--demo")
            {
                return RunDemo();
            }

            string source = GetOption(args, "--source");
            string target = GetOption(args, "--target");
            string output = GetOption(args, "--out");
            if (source == null || target == null)
            {
                Console.Error.WriteLine("Both --source and --target connection strings are required.");
                PrintUsage();
                return 1;
            }

            DatabaseSchema sourceSchema = SqlServerSchemaSource.ReadSchema(source);
            DatabaseSchema targetSchema = SqlServerSchemaSource.ReadSchema(target);
            return CompareAndPrint(sourceSchema, targetSchema, output);
        }

        private static int RunDemo()
        {
            Console.WriteLine("Demo mode: comparing two in-memory schemas, no SQL Server needed.");
            Console.WriteLine();
            return CompareAndPrint(DemoSchemas.Source(), DemoSchemas.Target(), null);
        }

        private static int CompareAndPrint(DatabaseSchema source, DatabaseSchema target, string outputPath)
        {
            var options = new ComparisonOptions();
            SchemaComparisonResult result = new SchemaComparer(options).Compare(source, target);

            Console.WriteLine("Source : " + source.DisplayName);
            Console.WriteLine("Target : " + target.DisplayName);
            Console.WriteLine("Objects: " + result.Differences.Count + "  (changed " + result.ChangeCount + ")");
            Console.WriteLine();

            foreach (ObjectDifference difference in result.Differences)
            {
                if (difference.Kind == DifferenceKind.Identical)
                {
                    continue;
                }

                Console.WriteLine(difference.Kind.ToString().PadRight(11) + difference.ObjectTypeLabel.PadRight(17) + difference.Key.FullName);
                foreach (ChangeDetail detail in difference.Details)
                {
                    Console.WriteLine(
                        "    " + detail.Type.ToString().PadRight(8)
                        + detail.Scope.ToString().PadRight(17)
                        + (detail.Name ?? string.Empty).PadRight(24)
                        + (detail.Property ?? string.Empty).PadRight(14)
                        + (detail.TargetValue == null ? detail.SourceValue : detail.TargetValue));
                }
            }

            var scriptOptions = SyncScriptOptions.ForTargetVersion(target.ProductVersion);
            List<ScriptStatement> statements = new SyncScriptGenerator(scriptOptions).Generate(result);
            string script = SyncScriptRenderer.Render(
                statements,
                scriptOptions,
                source.DisplayName,
                target.DisplayName,
                DateTime.UtcNow);

            Console.WriteLine();
            Console.WriteLine("Script statements: " + statements.Count + " (" + CountDestructive(statements) + " destructive)");
            if (outputPath != null)
            {
                System.IO.File.WriteAllText(outputPath, script);
                Console.WriteLine("Written to " + outputPath);
            }
            else
            {
                Console.WriteLine();
                Console.WriteLine(script);
            }

            return 0;
        }

        private static int CountDestructive(List<ScriptStatement> statements)
        {
            int count = 0;
            foreach (ScriptStatement statement in statements)
            {
                if (statement.IsDestructive)
                {
                    count++;
                }
            }

            return count;
        }

        private static string GetOption(string[] args, string name)
        {
            for (int index = 0; index < args.Length - 1; index++)
            {
                if (string.Equals(args[index], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[index + 1];
                }
            }

            return null;
        }

        private static void PrintUsage()
        {
            Console.WriteLine("ICS SQL COMPARE 1.0 - compare two SQL Server schemas and script the differences");
            Console.WriteLine();
            Console.WriteLine("  schemacompare --source \"<conn>\" --target \"<conn>\" [--out sync.sql]");
            Console.WriteLine("  schemacompare --demo");
            Console.WriteLine();
            Console.WriteLine("Nothing is executed against the target; the script is written for review.");
        }

    }
}
