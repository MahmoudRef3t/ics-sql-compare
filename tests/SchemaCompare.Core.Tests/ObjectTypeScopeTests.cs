using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Sql;
using SchemaCompare.Desktop.Schema;
using SchemaCompare.Desktop.Settings;
using SchemaCompare.Desktop.ViewModels;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    /// <summary>
    /// The type pills are not decoration: an object type that is not ticked is never read, never
    /// listed and never written into the script. These tests hold that promise down to the SQL text.
    /// </summary>
    public class ObjectTypeScopeTests
    {
        private static DatabaseSchema Source()
        {
            DatabaseSchema database = Sample.Database(
                Sample.Table(
                    "Account",
                    Sample.Column("Id", "int", 4, false, 1),
                    Sample.Column("Name", "nvarchar", 100, false, 2)));
            database.DatabaseName = "CityLand_Prod";
            database.Tables[0].Indexes.Add(Sample.PrimaryKey("PK_Account", "Id"));
            database.Tables[0].Indexes.Add(Sample.Index("IX_Account_Name", "Name"));
            database.ProgrammableObjects.Add(Sample.Module(
                ObjectKind.StoredProcedure,
                "usp_PostInvoice",
                "CREATE PROCEDURE dbo.usp_PostInvoice AS SELECT 1;"));
            database.ProgrammableObjects.Add(Sample.Module(
                ObjectKind.View,
                "vw_Accounts",
                "CREATE VIEW dbo.vw_Accounts AS SELECT Id FROM dbo.Account;"));
            return database;
        }

        private static DatabaseSchema Target()
        {
            DatabaseSchema database = Sample.Database(
                Sample.Table(
                    "Account",
                    Sample.Column("Id", "int", 4, false, 1),
                    Sample.Column("Name", "nvarchar", 50, false, 2)));
            database.DatabaseName = "CityLand_Test";
            database.Tables[0].Indexes.Add(Sample.PrimaryKey("PK_Account", "Id"));
            database.ProgrammableObjects.Add(Sample.Module(
                ObjectKind.StoredProcedure,
                "usp_PostInvoice",
                "CREATE PROCEDURE dbo.usp_PostInvoice AS SELECT 2;"));
            database.ProgrammableObjects.Add(Sample.Module(
                ObjectKind.View,
                "vw_Accounts",
                "CREATE VIEW dbo.vw_Accounts AS SELECT Id, Name FROM dbo.Account;"));
            return database;
        }

        private sealed class RecordingProvider : ISchemaProvider
        {
            private readonly DatabaseSchema _source;
            private readonly DatabaseSchema _target;
            private int _calls;

            public RecordingProvider(DatabaseSchema source, DatabaseSchema target)
            {
                _source = source;
                _target = target;
            }

            public SchemaScope LastScope { get; private set; }

            public int Reads
            {
                get { return _calls; }
            }

            public DatabaseSchema Read(string connectionString, SchemaScope scope)
            {
                LastScope = scope;
                _calls++;
                return _calls % 2 == 1 ? _source : _target;
            }

            public DatabaseSchema Read(string connectionString, SchemaScope scope, System.Action<string> onPhase)
            {
                return Read(connectionString, scope);
            }
        }

        private static MainViewModel CreateViewModel(RecordingProvider provider)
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

        private static ObjectTypeFilterViewModel Pill(MainViewModel viewModel, SchemaObjectCategory category)
        {
            foreach (ObjectTypeFilterViewModel filter in viewModel.TypeFilters)
            {
                if (filter.Category == category)
                {
                    return filter;
                }
            }

            throw new InvalidOperationException("no pill for " + category);
        }

        private static void TickOnly(MainViewModel viewModel, params SchemaObjectCategory[] categories)
        {
            foreach (ObjectTypeFilterViewModel filter in viewModel.TypeFilters)
            {
                bool wanted = Array.IndexOf(categories, filter.Category) >= 0;
                filter.IsIncluded = wanted;
            }
        }

        [Fact]
        public void TablesOnly_ReadsOnlyTablesAndWritesNoProcedureOrIndexStatement()
        {
            var provider = new RecordingProvider(Source(), Target());
            MainViewModel viewModel = CreateViewModel(provider);

            TickOnly(viewModel, SchemaObjectCategory.Tables);
            RunCompare(viewModel);

            // what was read
            Assert.NotNull(provider.LastScope);
            Assert.True(provider.LastScope.Tables);
            Assert.False(provider.LastScope.Procedures);
            Assert.False(provider.LastScope.Views);
            Assert.False(provider.LastScope.Indexes);

            // what is listed
            foreach (DifferenceItemViewModel item in viewModel.Differences)
            {
                Assert.True(
                    item.Key.Kind == ObjectKind.Table,
                    "a " + item.Key.Kind + " reached the object list with only Tables ticked");
            }

            // what is scripted
            Assert.NotEmpty(viewModel.Statements);
            Assert.Contains("ALTER TABLE", viewModel.ScriptText);
            foreach (ScriptItemViewModel statement in viewModel.Statements)
            {
                Assert.DoesNotContain("PROCEDURE", statement.Sql.ToUpperInvariant());
                Assert.DoesNotContain("VIEW", statement.Sql.ToUpperInvariant());
                Assert.DoesNotContain("INDEX", statement.Sql.ToUpperInvariant());
            }
        }

        [Fact]
        public void TurningIndexesOn_BringsTheIndexStatementBackWithoutLosingTheTableChange()
        {
            var provider = new RecordingProvider(Source(), Target());
            MainViewModel viewModel = CreateViewModel(provider);

            TickOnly(viewModel, SchemaObjectCategory.Tables);
            RunCompare(viewModel);
            Assert.DoesNotContain("INDEX", viewModel.ScriptText.ToUpperInvariant());

            // switching a type on that the last read skipped triggers a fresh read, by design
            Pill(viewModel, SchemaObjectCategory.Indexes).IsIncluded = true;
            var stopwatch = Stopwatch.StartNew();
            while (viewModel.IsBusy && stopwatch.ElapsedMilliseconds < 10000)
            {
                Thread.Sleep(10);
            }

            Assert.True(provider.LastScope.Indexes);
            Assert.Contains("INDEX", viewModel.ScriptText.ToUpperInvariant());
            Assert.Contains("ALTER TABLE", viewModel.ScriptText);
            Assert.DoesNotContain("PROCEDURE", viewModel.ScriptText.ToUpperInvariant());
        }

        [Fact]
        public void TurningATypeOff_DropsItFromTheListAndTheScriptWithoutTouchingTheDatabase()
        {
            var provider = new RecordingProvider(Source(), Target());
            MainViewModel viewModel = CreateViewModel(provider);

            TickOnly(
                viewModel,
                SchemaObjectCategory.Tables,
                SchemaObjectCategory.Views,
                SchemaObjectCategory.Procedures,
                SchemaObjectCategory.Indexes);
            RunCompare(viewModel);
            Assert.Contains("PROCEDURE", viewModel.ScriptText.ToUpperInvariant());

            int readsBefore = provider.Reads;
            Pill(viewModel, SchemaObjectCategory.Procedures).IsIncluded = false;
            Pill(viewModel, SchemaObjectCategory.Views).IsIncluded = false;

            Assert.DoesNotContain("PROCEDURE", viewModel.ScriptText.ToUpperInvariant());
            Assert.DoesNotContain("vw_Accounts", viewModel.ScriptText);
            foreach (DifferenceItemViewModel item in viewModel.Differences)
            {
                Assert.NotEqual(ObjectKind.StoredProcedure, item.Key.Kind);
                Assert.NotEqual(ObjectKind.View, item.Key.Kind);
            }

            // switching a type off is answered from the schemas already in hand
            Assert.Equal(readsBefore, provider.Reads);
            Assert.NotEmpty(viewModel.Differences);
        }

        [Fact]
        public void TheReaderAsksTheServerOnlyForTheTypesInScope()
        {
            var provider = new RecordingQueryProvider();
            new SqlServerSchemaReader(provider).Read(SchemaScope.Only(SchemaObjectCategory.Tables));

            Assert.Contains(provider.Queries, sql => sql.Contains("sys.columns"));
            Assert.Contains(provider.Queries, sql => sql.Contains("sys.indexes"));
            // triggers come with tables, but the procedure and view bodies are never asked for
            Assert.Contains(provider.Queries, sql => sql.Contains("sys.sql_modules") && sql.Contains("'TR'"));
            Assert.DoesNotContain(provider.Queries, sql => sql.Contains("'P'"));
            Assert.DoesNotContain(provider.Queries, sql => sql.Contains("'V'"));
            Assert.DoesNotContain(provider.Queries, sql => sql.Contains("sys.sequences"));
            Assert.DoesNotContain(provider.Queries, sql => sql.Contains("sys.synonyms"));
            // keys and checks belong to the table, so they travel with it
            Assert.Contains(provider.Queries, sql => sql.Contains("sys.foreign_keys"));
        }

        [Fact]
        public void TheReaderAsksForEverythingWhenNoScopeIsGiven()
        {
            var provider = new RecordingQueryProvider();
            new SqlServerSchemaReader(provider).Read();

            Assert.Contains(provider.Queries, sql => sql.Contains("sys.sql_modules"));
            Assert.Contains(provider.Queries, sql => sql.Contains("sys.sequences"));
            Assert.Contains(provider.Queries, sql => sql.Contains("sys.synonyms"));
        }

        [Fact]
        public void AServerWithoutSequencesCostsOnlyTheSequences()
        {
            // This is the 1.3.0 field failure: "Invalid object name 'sys.sequences'" killed the
            // whole comparison. It must cost that one type and nothing else.
            var provider = new FailingQueryProvider("sys.sequences");
            DatabaseSchema schema = new SqlServerSchemaReader(provider).Read();

            Assert.Single(schema.SkippedTypes);
            Assert.Equal(SchemaObjectCategory.Sequences, schema.SkippedTypes[0].Category);
            Assert.Contains("sys.sequences", schema.SkippedTypes[0].Reason);
        }

        [Fact]
        public void ASkippedTypeGreysOutItsPillInsteadOfTakingTheScreenDown()
        {
            var provider = new FailingQueryProvider("sys.sequences");
            var settings = new SettingsService(new InMemorySettingsStore());
            var viewModel = new MainViewModel(new BrokenSchemaProvider(provider), settings, new ThemeService(settings));
            viewModel.Source.Server = "SRV";
            viewModel.Source.Database = "A";
            viewModel.Target.Server = "SRV";
            viewModel.Target.Database = "B";

            RunCompare(viewModel);

            ObjectTypeFilterViewModel sequences = Pill(viewModel, SchemaObjectCategory.Sequences);
            Assert.False(sequences.IsAvailable);
            Assert.False(sequences.IsIncluded);
            Assert.Contains("sys.sequences", sequences.ToolTipText);
            Assert.Contains("skipped", viewModel.StatusText);

            // the comparison itself was not treated as a failure
            Assert.False(viewModel.HasStatusDetail);
            Assert.False(viewModel.IsBusy);
        }

        private sealed class BrokenSchemaProvider : ISchemaProvider
        {
            private readonly ISqlQueryProvider _queries;

            public BrokenSchemaProvider(ISqlQueryProvider queries)
            {
                _queries = queries;
            }

            public DatabaseSchema Read(string connectionString, SchemaScope scope)
            {
                return new SqlServerSchemaReader(_queries).Read(scope);
            }

            public DatabaseSchema Read(string connectionString, SchemaScope scope, System.Action<string> onPhase)
            {
                return new SqlServerSchemaReader(_queries).Read(scope, onPhase);
            }
        }

        private sealed class FailingQueryProvider : ISqlQueryProvider
        {
            private readonly string _failingMarker;

            public FailingQueryProvider(string failingMarker)
            {
                _failingMarker = failingMarker;
            }

            public IReadOnlyList<IDictionary<string, object>> Query(string sql)
            {
                if (sql.Contains(_failingMarker))
                {
                    throw new InvalidOperationException("Invalid object name '" + _failingMarker + "'.");
                }

                return new List<IDictionary<string, object>>();
            }
        }

        private sealed class RecordingQueryProvider : ISqlQueryProvider
        {
            public readonly List<string> Queries = new List<string>();

            public IReadOnlyList<IDictionary<string, object>> Query(string sql)
            {
                Queries.Add(sql);
                return new List<IDictionary<string, object>>();
            }
        }

        [Fact]
        public void TheComparerDropsWhatIsOutOfScope()
        {
            var options = new ComparisonOptions { Scope = SchemaScope.Only(SchemaObjectCategory.Tables) };
            SchemaComparisonResult result = new SchemaComparer(options).Compare(Source(), Target());

            foreach (ObjectDifference difference in result.Differences)
            {
                Assert.Equal(ObjectKind.Table, difference.Key.Kind);
                foreach (ChangeDetail detail in difference.Details)
                {
                    Assert.NotEqual(ChangeScope.Index, detail.Scope);
                }
            }
        }

        [Fact]
        public void IndexesAloneReportOnlyIndexChanges()
        {
            var options = new ComparisonOptions { Scope = SchemaScope.Only(SchemaObjectCategory.Indexes) };
            SchemaComparisonResult result = new SchemaComparer(options).Compare(Source(), Target());

            Assert.NotEmpty(result.Differences);
            foreach (ObjectDifference difference in result.Differences)
            {
                Assert.Equal(ObjectKind.Table, difference.Key.Kind);
                Assert.True(difference.Details.Count > 0);
                foreach (ChangeDetail detail in difference.Details)
                {
                    Assert.Equal(ChangeScope.Index, detail.Scope);
                }
            }
        }

        [Fact]
        public void AnEmptyScopeComparesNothingAtAll()
        {
            var options = new ComparisonOptions { Scope = SchemaScope.Only() };
            SchemaComparisonResult result = new SchemaComparer(options).Compare(Source(), Target());

            Assert.Empty(result.Differences);
        }
    }
}
