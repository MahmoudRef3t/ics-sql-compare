using System.Collections.Generic;
using System.Linq;
using SchemaCompare.Core.Model;
using SchemaCompare.Desktop.Schema;
using SchemaCompare.Desktop.Settings;
using SchemaCompare.Desktop.ViewModels;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    /// <summary>
    /// The object list is grouped by object type and each section can be folded shut. A folded
    /// section must hide exactly its own rows, keep the rest of the list alone, survive a filter
    /// change, and never leave a row hidden behind an open header.
    /// </summary>
    public class ObjectGroupingTests
    {
        private static MainViewModel CreateViewModel()
        {
            var settings = new SettingsService(new InMemorySettingsStore());
            var viewModel = new MainViewModel(new StubSchemaProvider(), settings, new ThemeService(settings));
            viewModel.LoadDemo();
            return viewModel;
        }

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

        [Fact]
        public void TheListHasMoreThanOneSection()
        {
            MainViewModel viewModel = CreateViewModel();

            List<string> sections = viewModel.Differences.Select(item => item.TypeLabel).Distinct().ToList();

            Assert.True(sections.Count > 1, "the demo data should span more than one object type");
        }

        [Fact]
        public void FoldingASectionHidesOnlyItsOwnRows()
        {
            MainViewModel viewModel = CreateViewModel();
            string section = viewModel.Differences[0].TypeLabel;

            viewModel.ToggleGroup(section);

            Assert.True(viewModel.IsGroupCollapsed(section));
            Assert.Contains(section, viewModel.CollapsedGroups);
            foreach (DifferenceItemViewModel row in viewModel.Differences)
            {
                Assert.Equal(row.TypeLabel == section, row.IsGroupCollapsed);
            }
        }

        [Fact]
        public void FoldingTwiceOpensTheSectionAgain()
        {
            MainViewModel viewModel = CreateViewModel();
            string section = viewModel.Differences[0].TypeLabel;

            viewModel.ToggleGroup(section);
            viewModel.ToggleGroup(section);

            Assert.False(viewModel.IsGroupCollapsed(section));
            Assert.Empty(viewModel.CollapsedGroups);
            Assert.All(viewModel.Differences, row => Assert.False(row.IsGroupCollapsed));
        }

        [Fact]
        public void FoldingASectionLeavesTheSelectionAlone()
        {
            MainViewModel viewModel = CreateViewModel();
            DifferenceItemViewModel selected = viewModel.SelectedDifference;
            Assert.NotNull(selected);

            string otherSection = viewModel.Differences
                .Select(item => item.TypeLabel)
                .First(label => label != selected.TypeLabel);
            viewModel.ToggleGroup(otherSection);

            Assert.Same(selected, viewModel.SelectedDifference);
            Assert.NotEmpty(viewModel.Details);
        }

        [Fact]
        public void AFoldedSectionStaysFoldedWhenTheFilterChanges()
        {
            MainViewModel viewModel = CreateViewModel();
            string section = viewModel.Differences[0].TypeLabel;
            viewModel.ToggleGroup(section);

            viewModel.ShowChangedCommand.Execute(null);

            Assert.True(viewModel.IsGroupCollapsed(section));
            foreach (DifferenceItemViewModel row in viewModel.Differences.Where(item => item.TypeLabel == section))
            {
                Assert.True(row.IsGroupCollapsed);
            }
        }

        [Fact]
        public void AnEmptyGroupNameIsIgnored()
        {
            MainViewModel viewModel = CreateViewModel();

            viewModel.ToggleGroup(null);
            viewModel.ToggleGroup(string.Empty);

            Assert.Empty(viewModel.CollapsedGroups);
            Assert.All(viewModel.Differences, row => Assert.False(row.IsGroupCollapsed));
        }

        [Fact]
        public void SectionsFollowTheTypeOrderTablesFirst()
        {
            MainViewModel viewModel = CreateViewModel();

            List<DifferenceItemViewModel> rows = viewModel.Differences.ToList();
            List<int> order = rows.Select(row => row.TypeOrder).ToList();

            Assert.Equal(order.OrderBy(value => value).ToList(), order);
            foreach (DifferenceItemViewModel row in rows.Where(item => item.TypeLabel == "Table"))
            {
                Assert.Equal(0, row.TypeOrder);
            }
        }
    }
}
