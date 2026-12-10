using System;
using System.Collections.Generic;
using System.Globalization;
using SchemaCompare.Core;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Data;
using SchemaCompare.Core.Demo;
using SchemaCompare.Core.History;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Reporting;
using SchemaCompare.Core.Script;
using SchemaCompare.Core.Sql;
using SchemaCompare.Data.SqlServer;

namespace SchemaCompare.Cli
{
    /// <summary>
    /// Headless entry point for CI: compare two databases, write the sync script, write an HTML report,
    /// and exit with a code the build can act on.
    /// Exit codes: 0 = no differences (or --fail-on-diff not asked and everything ran),
    ///             1 = differences found and --fail-on-diff was set, 2 = an error.
    /// </summary>
    public static class Program
    {
        private const int ExitOk = 0;
        private const int ExitDifferences = 1;
        private const int ExitError = 2;

        public static int Main(string[] args)
        {
            if (args.Length == 0 || args[0] == "--help" || args[0] == "-h" || args[0] == "help")
            {
                PrintUsage();
                return args.Length == 0 ? ExitError : ExitOk;
            }

            string command = args[0].ToLowerInvariant();
            try
            {
                switch (command)
                {
                    case "--demo":
                    case "demo":
                        return RunDemo(args);
                    case "compare":
                    case "schema":
                        return RunSchemaCompare(args);
                    case "data":
                        return RunDataCompare(args);
                    case "test":
                        return RunConnectionTest(args);
                    case "version":
                    case "--version":
                        Console.WriteLine(ProductInfo.Title);
                        return ExitOk;
                    default:
                        // Backwards compatible: --source ... --target ...
                        if (HasOption(args, "--source"))
                        {
                            return RunSchemaCompare(args);
                        }

                        Console.Error.WriteLine("Unknown command: " + args[0]);
                        PrintUsage();
                        return ExitError;
                }
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("ERROR: " + exception.Message);
                return ExitError;
            }
        }

        private static int RunSchemaCompare(string[] args)
        {
            string source = GetOption(args, "--source");
            string target = GetOption(args, "--target");
            if (source == null || target == null)
            {
                Console.Error.WriteLine("Both --source and --target connection strings are required.");
                return ExitError;
            }

            bool failOnDiff = HasOption(args, "--fail-on-diff");
            DatabaseSchema sourceSchema = SqlServerSchemaSource.ReadSchema(source);
            DatabaseSchema targetSchema = SqlServerSchemaSource.ReadSchema(target);
            SchemaComparisonResult result = new SchemaComparer(new ComparisonOptions()).Compare(sourceSchema, targetSchema);

            Console.WriteLine("Source : " + sourceSchema.DisplayName);
            Console.WriteLine("Target : " + targetSchema.DisplayName);
            Console.WriteLine("Objects: " + result.Differences.Count + "  (changed " + result.ChangeCount + ")");
            PrintDifferences(result);

            SyncScriptOptions scriptOptions = SyncScriptOptions.ForTargetVersion(targetSchema.ProductVersion);
            List<ScriptStatement> statements = new SyncScriptGenerator(scriptOptions).Generate(result);
            string script = SyncScriptRenderer.Render(statements, scriptOptions, sourceSchema.DisplayName, targetSchema.DisplayName, DateTime.UtcNow);

            string scriptPath = GetOption(args, "--script") ?? GetOption(args, "--out");
            if (scriptPath != null)
            {
                System.IO.File.WriteAllText(scriptPath, script);
                Console.WriteLine("Script   : " + scriptPath + " (" + statements.Count + " statements, " + CountDestructive(statements) + " destructive)");
            }

            string reportPath = GetOption(args, "--report");
            if (reportPath != null)
            {
                string html = HtmlReportBuilder.BuildSchemaReport(result, new HtmlReportOptions
                {
                    Title = "Schema comparison",
                    SourceLabel = sourceSchema.DisplayName,
                    TargetLabel = targetSchema.DisplayName,
                    GeneratedUtc = DateTime.UtcNow,
                    ScriptText = script,
                    Note = ProductInfo.ReportFooter + " (command line)"
                });
                System.IO.File.WriteAllText(reportPath, html);
                Console.WriteLine("Report   : " + reportPath);
            }

            string csvPath = GetOption(args, "--csv");
            if (csvPath != null)
            {
                System.IO.File.WriteAllText(csvPath, CsvReportBuilder.BuildSchemaCsv(result));
                Console.WriteLine("CSV      : " + csvPath);
            }

            return result.HasChanges && failOnDiff ? ExitDifferences : ExitOk;
        }

        private static int RunDataCompare(string[] args)
        {
            string source = GetOption(args, "--source");
            string target = GetOption(args, "--target");
            if (source == null || target == null)
            {
                Console.Error.WriteLine("Both --source and --target connection strings are required.");
                return ExitError;
            }

            bool failOnDiff = HasOption(args, "--fail-on-diff");
            DatabaseSchema sourceSchema = SqlServerSchemaSource.ReadSchema(source);
            DatabaseSchema targetSchema = SqlServerSchemaSource.ReadSchema(target);

            DataComparisonResult result;
            using (var sourceProvider = new SqlConnectionQueryProvider(source))
            using (var targetProvider = new SqlConnectionQueryProvider(target))
            {
                var engine = new DataComparisonEngine(
                    new SqlServerDataReader(sourceProvider),
                    new SqlServerDataReader(targetProvider),
                    new DataCompareOptions());
                result = engine.Compare(sourceSchema, targetSchema);
            }

            Console.WriteLine("Tables compared: " + result.ComparedTableCount + "  (skipped " + result.SkippedTableCount + ")");
            Console.WriteLine("Row changes    : " + result.TotalChanges);
            foreach (TableDataResult table in result.Tables)
            {
                if (table.IsSkipped)
                {
                    Console.WriteLine("  skipped " + table.FullName + ": " + table.SkipReason);
                }
                else if (table.ChangeCount > 0)
                {
                    Console.WriteLine("  " + table.FullName.PadRight(40) + "+" + table.InsertCount + " ~" + table.UpdateCount + " -" + table.DeleteCount);
                }
            }

            List<ScriptStatement> statements = DataScriptBuilder.Build(result, new DataScriptOptions());
            SyncScriptOptions scriptOptions = new SyncScriptOptions();
            string script = SyncScriptRenderer.Render(statements, scriptOptions, sourceSchema.DisplayName, targetSchema.DisplayName, DateTime.UtcNow, "data sync script");

            string scriptPath = GetOption(args, "--script") ?? GetOption(args, "--out");
            if (scriptPath != null)
            {
                System.IO.File.WriteAllText(scriptPath, script);
                Console.WriteLine("Script   : " + scriptPath + " (" + statements.Count + " statements)");
            }

            string reportPath = GetOption(args, "--report");
            if (reportPath != null)
            {
                System.IO.File.WriteAllText(reportPath, HtmlReportBuilder.BuildDataReport(result, new HtmlReportOptions
                {
                    Title = "Data comparison",
                    SourceLabel = sourceSchema.DisplayName,
                    TargetLabel = targetSchema.DisplayName,
                    GeneratedUtc = DateTime.UtcNow,
                    ScriptText = script,
                    Note = ProductInfo.ReportFooter + " (command line)"
                }));
                Console.WriteLine("Report   : " + reportPath);
            }

            string csvPath = GetOption(args, "--csv");
            if (csvPath != null)
            {
                System.IO.File.WriteAllText(csvPath, CsvReportBuilder.BuildDataCsv(result));
                Console.WriteLine("CSV      : " + csvPath);
            }

            return result.TotalChanges > 0 && failOnDiff ? ExitDifferences : ExitOk;
        }

        private static int RunConnectionTest(string[] args)
        {
            string connection = GetOption(args, "--connection") ?? GetOption(args, "--source");
            if (connection == null)
            {
                Console.Error.WriteLine("--connection is required.");
                return ExitError;
            }

            Core.Sql.ConnectionTestResult result = SqlServerConnection.Test(connection);
            Console.WriteLine(result.Success ? "OK: " + result.Message : "FAILED (" + result.Kind + "): " + result.Message);
            return result.Success ? ExitOk : ExitError;
        }

        private static int RunDemo(string[] args)
        {
            Console.WriteLine("Demo mode: comparing two in-memory schemas, no SQL Server needed.");
            SchemaComparisonResult result = new SchemaComparer(new ComparisonOptions()).Compare(DemoSchemas.Source(), DemoSchemas.Target());
            Console.WriteLine("Objects: " + result.Differences.Count + "  (changed " + result.ChangeCount + ")");
            PrintDifferences(result);
            return ExitOk;
        }

        private static void PrintDifferences(SchemaComparisonResult result)
        {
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

        private static bool HasOption(string[] args, string name)
        {
            foreach (string arg in args)
            {
                if (string.Equals(arg, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static void PrintUsage()
        {
            Console.WriteLine(ProductInfo.Title + " - compare two SQL Server databases from the command line");
            Console.WriteLine();
            Console.WriteLine("  IcsSqlCompare.Cli compare --source \"<conn>\" --target \"<conn>\" [--script out.sql] [--report out.html] [--csv out.csv] [--fail-on-diff]");
            Console.WriteLine("  IcsSqlCompare.Cli data    --source \"<conn>\" --target \"<conn>\" [--script out.sql] [--report out.html] [--csv out.csv] [--fail-on-diff]");
            Console.WriteLine("  IcsSqlCompare.Cli test    --connection \"<conn>\"");
            Console.WriteLine("  IcsSqlCompare.Cli demo");
            Console.WriteLine();
            Console.WriteLine("Exit codes: 0 = ran and found nothing to do (or --fail-on-diff was not used),");
            Console.WriteLine("            1 = differences found and --fail-on-diff was used, 2 = error.");
            Console.WriteLine();
            Console.WriteLine("Nothing is executed against either database; the script is written for review.");
        }
    }
}
