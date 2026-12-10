using System;
using System.IO;
using SchemaCompare.Desktop.Settings;
using SchemaCompare.Desktop.ViewModels;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class MainViewModelTests
    {
        private static MainViewModel CreateViewModel()
        {
            var settings = new SettingsService(new InMemorySettingsStore());
            var viewModel = new MainViewModel(new StubSchemaProvider(), settings, new ThemeService(settings));
            viewModel.LoadDemo();
            return viewModel;
        }

        private sealed class StubSchemaProvider : Desktop.Schema.ISchemaProvider
        {
            public SchemaCompare.Core.Model.DatabaseSchema Read(string connectionString, SchemaCompare.Core.Model.SchemaScope scope)
            {
                return SchemaCompare.Core.Demo.DemoSchemas.Source();
            }

            public SchemaCompare.Core.Model.DatabaseSchema Read(string connectionString, SchemaCompare.Core.Model.SchemaScope scope, System.Action<string> onPhase)
            {
                return Read(connectionString, scope);
            }
        }

        [Fact]
        public void LoadDemo_FillsDifferencesDetailsAndScript()
        {
            MainViewModel viewModel = CreateViewModel();

            Assert.NotEmpty(viewModel.Differences);
            Assert.NotNull(viewModel.SelectedDifference);
            Assert.NotEmpty(viewModel.Details);
            Assert.NotEmpty(viewModel.Statements);
            Assert.Contains("ALTER TABLE", viewModel.ScriptText);
            Assert.Equal(viewModel.Statements.Count, viewModel.SelectedStatementCount);
        }

        [Fact]
        public void SelectingADifference_ShowsBothDdlSides()
        {
            MainViewModel viewModel = CreateViewModel();
            DifferenceItemViewModel tableDifference = null;
            foreach (DifferenceItemViewModel item in viewModel.Differences)
            {
                if (item.Key.Kind == SchemaCompare.Core.Model.ObjectKind.Table)
                {
                    tableDifference = item;
                    break;
                }
            }

            Assert.NotNull(tableDifference);
            viewModel.SelectedDifference = tableDifference;

            Assert.Contains("CREATE TABLE", viewModel.SourceDdl);
            Assert.Contains("CREATE TABLE", viewModel.TargetDdl);
            Assert.NotEqual(viewModel.SourceDdl, viewModel.TargetDdl);
        }

        [Fact]
        public void UntickingAStatement_RemovesItFromTheScript()
        {
            MainViewModel viewModel = CreateViewModel();
            ScriptItemViewModel statement = null;
            foreach (ScriptItemViewModel item in viewModel.Statements)
            {
                if (!item.IsManual)
                {
                    statement = item;
                    break;
                }
            }

            Assert.NotNull(statement);
            int before = viewModel.SelectedStatementCount;
            statement.IsSelected = false;

            Assert.Equal(before - 1, viewModel.SelectedStatementCount);
            Assert.DoesNotContain(statement.Sql, viewModel.ScriptText);
        }

        [Fact]
        public void TogglingTheme_FlipsTheFlagTheWindowBindsTo()
        {
            MainViewModel viewModel = CreateViewModel();
            Assert.False(viewModel.IsDarkTheme); // a fresh install opens in light

            viewModel.ToggleThemeCommand.Execute(null);

            Assert.True(viewModel.IsDarkTheme);
            Assert.Equal("Dark", viewModel.ThemeName);
        }

        [Fact]
        public void ExportScript_WritesTheReviewedScriptToDisk()
        {
            MainViewModel viewModel = CreateViewModel();
            string path = Path.Combine(Path.GetTempPath(), "schemacompare-tests", Guid.NewGuid().ToString("N") + ".sql");
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            viewModel.ExportScriptTo(path);

            string text = File.ReadAllText(path);
            Assert.Contains("ICS SQL COMPARE", text);
            Assert.Contains("ALTER TABLE", text);
        }
    }
}
