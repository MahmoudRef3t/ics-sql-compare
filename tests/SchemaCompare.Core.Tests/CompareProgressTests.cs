using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using SchemaCompare.Core.Demo;
using SchemaCompare.Core.Model;
using SchemaCompare.Desktop.Schema;
using SchemaCompare.Desktop.Settings;
using SchemaCompare.Desktop.ViewModels;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    /// <summary>
    /// The progress card must count real steps, not invent a number. These tests drive a full
    /// comparison through the view model and check the steps it reports.
    /// </summary>
    public class CompareProgressTests
    {
        /// <summary>Reads the demo schema and reports the phases the real reader reports.</summary>
        private sealed class PhaseReportingProvider : ISchemaProvider
        {
            public readonly List<string> Reported = new List<string>();

            public DatabaseSchema Read(string connectionString, SchemaScope scope)
            {
                return Read(connectionString, scope, null);
            }

            public DatabaseSchema Read(string connectionString, SchemaScope scope, Action<string> onPhase)
            {
                string[] phases = { "tables", "indexes", "keys", "programmable", "sequences", "synonyms" };
                foreach (string phase in phases)
                {
                    Reported.Add(phase);
                    if (onPhase != null)
                    {
                        onPhase(phase);
                    }
                }

                return connectionString.Contains("Prod") ? DemoSchemas.Source() : DemoSchemas.Target();
            }
        }

        private static MainViewModel CreateViewModel(ISchemaProvider provider)
        {
            var settings = new SettingsService(new InMemorySettingsStore());
            var viewModel = new MainViewModel(provider, settings, new ThemeService(settings));
            viewModel.Source.Server = "SRV-SQL01";
            viewModel.Source.Database = "CityLand_Prod";
            viewModel.Target.Server = "SRV-SQL01";
            viewModel.Target.Database = "CityLand_Test";
            return viewModel;
        }

        private static void RunCompare(MainViewModel viewModel)
        {
            viewModel.CompareCommand.Execute(null);
            var stopwatch = Stopwatch.StartNew();
            while (viewModel.IsBusy && stopwatch.ElapsedMilliseconds < 10000)
            {
                Thread.Sleep(10);
            }

            Assert.False(viewModel.IsBusy, "the comparison never finished");
        }

        [Fact]
        public void Compare_PlansOneStepPerPhasePerSidePlusTheCompareStep()
        {
            var provider = new PhaseReportingProvider();
            MainViewModel viewModel = CreateViewModel(provider);

            RunCompare(viewModel);

            // Both sides read every phase, so the plan is 2 x phases plus the final compare step.
            Assert.Equal(provider.Reported.Count, viewModel.CompareSteps.Count - 1);
            Assert.Equal("Compare and build the script", viewModel.CompareSteps[viewModel.CompareSteps.Count - 1].Label);
            Assert.Contains(viewModel.CompareSteps, step => step.Side == "Source");
            Assert.Contains(viewModel.CompareSteps, step => step.Side == "Target");
        }

        [Fact]
        public void Compare_FinishesEveryStepAndReachesAHundredPercent()
        {
            MainViewModel viewModel = CreateViewModel(new PhaseReportingProvider());

            RunCompare(viewModel);

            Assert.All(viewModel.CompareSteps, step => Assert.Equal(CompareStepState.Done, step.State));
            Assert.Equal(100, viewModel.ProgressPercent);
            Assert.Equal("100%", viewModel.ProgressPercentText);
            Assert.False(viewModel.IsComparing);
        }

        [Fact]
        public void Progress_NeverGoesBackwardsWhileTheComparisonRuns()
        {
            MainViewModel viewModel = CreateViewModel(new PhaseReportingProvider());
            var seen = new List<int>();
            viewModel.PropertyChanged += (sender, args) =>
            {
                if (args.PropertyName == "ProgressPercent")
                {
                    seen.Add(viewModel.ProgressPercent);
                }
            };

            RunCompare(viewModel);

            Assert.NotEmpty(seen);
            for (int index = 1; index < seen.Count; index++)
            {
                Assert.True(seen[index] >= seen[index - 1], "the percentage went backwards: " + seen[index - 1] + " then " + seen[index]);
            }
        }

        [Fact]
        public void Compare_ClearsTheStaleFlagAndChangesTheButtonBack()
        {
            MainViewModel viewModel = CreateViewModel(new PhaseReportingProvider());

            RunCompare(viewModel);
            Assert.False(viewModel.IsCompareStale);
            Assert.Equal("Compare", viewModel.CompareButtonText);

            viewModel.Target.Database = "CityLand_Test2";

            Assert.True(viewModel.IsCompareStale);
            Assert.Equal("Compare again", viewModel.CompareButtonText);

            RunCompare(viewModel);
            Assert.False(viewModel.IsCompareStale);
            Assert.Equal("Compare", viewModel.CompareButtonText);
        }

        [Fact]
        public void Compare_IsNotStaleBeforeTheFirstComparison()
        {
            MainViewModel viewModel = CreateViewModel(new PhaseReportingProvider());

            viewModel.Target.Database = "SomethingElse";

            Assert.False(viewModel.IsCompareStale);
            Assert.Equal("Compare", viewModel.CompareButtonText);
        }
    }
}
