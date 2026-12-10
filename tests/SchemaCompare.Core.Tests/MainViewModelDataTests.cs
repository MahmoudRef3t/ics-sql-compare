using System.Collections.Generic;
using System.IO;
using SchemaCompare.Core.Data;
using SchemaCompare.Core.Model;
using SchemaCompare.Desktop.Schema;
using SchemaCompare.Desktop.Settings;
using SchemaCompare.Desktop.ViewModels;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class MainViewModelDataTests
    {
        private sealed class StubSchemaProvider : ISchemaProvider
        {
            public DatabaseSchema Read(string connectionString, SchemaScope scope)
            {
                return SchemaCompare.Core.Demo.DemoSchemas.Source();
            }

            public DatabaseSchema Read(string connectionString, SchemaScope scope, System.Action<string> onPhase)
            {
                return Read(connectionString, scope);
            }
        }

        private static MainViewModel CreateViewModel()
        {
            var settings = new SettingsService(new InMemorySettingsStore());
            var viewModel = new MainViewModel(new StubSchemaProvider(), settings, new ThemeService(settings));
            viewModel.LoadDemo();
            return viewModel;
        }

        private static TableSchema CustomerTable()
        {
            TableSchema table = Sample.Table(
                "CL_DIST",
                Sample.Column("CUST_NO", "int"),
                Sample.Column("NAME", "nvarchar", 100, true, 2));
            table.Indexes.Add(Sample.PrimaryKey("PK_CL_DIST", "CUST_NO"));
            return table;
        }

        private static DataComparisonResult ResultWithOneChange(TableSchema table)
        {
            var result = new DataComparisonResult();
            var tableResult = new TableDataResult(table, DataKeyResolver.Resolve(table));
            var change = new RowChange(
                RowChangeKind.Insert,
                table.Key,
                new List<ColumnValue> { new ColumnValue("CUST_NO", 7, "int") });
            change.Values.Add(new ColumnValue("CUST_NO", 7, "int"));
            change.Values.Add(new ColumnValue("NAME", "Mona", "nvarchar"));
            tableResult.Changes.Add(change);
            tableResult.InsertCount = 1;
            result.Tables.Add(tableResult);
            return result;
        }

        [Fact]
        public void ApplyDataResult_FillsTheTableListAndTheDataScript()
        {
            MainViewModel viewModel = CreateViewModel();

            viewModel.ApplyDataResult(ResultWithOneChange(CustomerTable()));

            Assert.Single(viewModel.DataTables);
            Assert.True(viewModel.IsDataTab);
            Assert.Equal("Data script", viewModel.DrawerTitle);
            Assert.Single(viewModel.DrawerStatements);
            Assert.Contains("INSERT INTO [dbo].[CL_DIST]", viewModel.DrawerScriptText);
            Assert.Contains("data sync script", viewModel.DrawerScriptText);
            Assert.Equal(1, viewModel.DrawerSelectedCount);
            Assert.Contains("1 row differs", viewModel.DataSummary);
        }

        [Fact]
        public void SelectingATable_ShowsItsRowChanges()
        {
            MainViewModel viewModel = CreateViewModel();
            viewModel.ApplyDataResult(ResultWithOneChange(CustomerTable()));

            Assert.Single(viewModel.DataRows);
            Assert.Equal("CUST_NO=7", viewModel.DataRows[0].KeyText);
            Assert.Equal("insert", viewModel.DataRows[0].Kind);
        }

        [Fact]
        public void SchemaTabStillShowsTheSchemaScript()
        {
            MainViewModel viewModel = CreateViewModel();
            viewModel.ApplyDataResult(ResultWithOneChange(CustomerTable()));

            viewModel.ShowSchemaTabCommand.Execute(null);

            Assert.True(viewModel.IsSchemaTab);
            Assert.Equal("Sync script", viewModel.DrawerTitle);
            Assert.Same(viewModel.Statements, viewModel.DrawerStatements);
            Assert.Contains("ALTER TABLE", viewModel.DrawerScriptText);
        }

        [Fact]
        public void FallbackKeyIsSpelledOutForTheUser()
        {
            TableSchema table = Sample.Table("CL_ITEM", Sample.Column("CODE", "nvarchar", 100));
            IndexSchema unique = Sample.Index("IX_CL_ITEM_CODE", "CODE");
            unique.IsUnique = true;
            table.Indexes.Add(unique);

            var result = new DataComparisonResult();
            result.Tables.Add(new TableDataResult(table, DataKeyResolver.Resolve(table)));

            MainViewModel viewModel = CreateViewModel();
            viewModel.ApplyDataResult(result);

            Assert.Single(viewModel.DataTables);
            Assert.True(viewModel.DataTables[0].IsFallbackKey);
            Assert.Contains("no primary key", viewModel.DataTables[0].KeyText);
            Assert.Contains("IX_CL_ITEM_CODE", viewModel.DataTables[0].KeyText);
        }

        [Fact]
        public void SkippedTableShowsItsReason()
        {
            TableSchema table = Sample.Table("CL_LOG", Sample.Column("MESSAGE", "nvarchar", 400, true));
            var result = new DataComparisonResult();
            result.Tables.Add(TableDataResult.Skipped(table, DataKeyChoice.None("no key"), "no primary key and no unique index"));

            MainViewModel viewModel = CreateViewModel();
            viewModel.ApplyDataResult(result);

            Assert.True(viewModel.DataTables[0].IsSkipped);
            Assert.Contains("no primary key", viewModel.DataTables[0].Summary);
            Assert.Empty(viewModel.DataStatements);
        }

        [Fact]
        public void ExportOnTheDataTabWritesTheDataScript()
        {
            MainViewModel viewModel = CreateViewModel();
            viewModel.ApplyDataResult(ResultWithOneChange(CustomerTable()));

            string path = Path.Combine(Path.GetTempPath(), "ics-sql-compare-tests", System.Guid.NewGuid().ToString("N") + ".sql");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            viewModel.ExportScriptTo(path);

            string text = File.ReadAllText(path);
            Assert.Contains("INSERT INTO [dbo].[CL_DIST]", text);
            Assert.Contains("data sync script", text);
        }

        [Fact]
        public void SchemaComparisonResetsStaleRowResults()
        {
            MainViewModel viewModel = CreateViewModel();
            viewModel.ApplyDataResult(ResultWithOneChange(CustomerTable()));

            viewModel.LoadDemo();

            Assert.Empty(viewModel.DataTables);
            Assert.Empty(viewModel.DataStatements);
            Assert.False(viewModel.HasDataComparison);
            Assert.Equal("no data comparison yet", viewModel.DataSummary);
        }

        [Fact]
        public void UntickingAStatementDropsItFromTheDataScript()
        {
            MainViewModel viewModel = CreateViewModel();
            viewModel.ApplyDataResult(ResultWithOneChange(CustomerTable()));

            viewModel.DrawerStatements[0].IsSelected = false;

            Assert.Equal(0, viewModel.DrawerSelectedCount);
            Assert.DoesNotContain("INSERT INTO", viewModel.DrawerScriptText);
        }
    }
}
