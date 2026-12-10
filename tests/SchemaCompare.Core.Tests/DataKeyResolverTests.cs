using SchemaCompare.Core.Data;
using SchemaCompare.Core.Model;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class DataKeyResolverTests
    {
        [Fact]
        public void PrimaryKeyIsPreferred()
        {
            TableSchema table = Sample.Table(
                "CL_DIST",
                Sample.Column("CUST_NO", "int"),
                Sample.Column("CODE", "nvarchar", 100, true, 2));
            table.Indexes.Add(Sample.PrimaryKey("PK_CL_DIST", "CUST_NO"));
            IndexSchema unique = Sample.Index("IX_CL_DIST_CODE", "CODE");
            unique.IsUnique = true;
            table.Indexes.Add(unique);

            DataKeyChoice choice = DataKeyResolver.Resolve(table);

            Assert.Equal(DataKeySource.PrimaryKey, choice.Source);
            Assert.Equal("CUST_NO", Assert.Single(choice.Columns));
            Assert.False(choice.IsFallback);
            Assert.Contains("PK_CL_DIST", choice.Reason);
        }

        [Fact]
        public void UniqueIndexIsUsedWhenThereIsNoPrimaryKey()
        {
            TableSchema table = Sample.Table(
                "CL_ITEM",
                Sample.Column("CODE", "nvarchar", 100),
                Sample.Column("NAME", "nvarchar", 100, true, 2));
            IndexSchema unique = Sample.Index("IX_CL_ITEM_CODE", "CODE");
            unique.IsUnique = true;
            table.Indexes.Add(unique);

            DataKeyChoice choice = DataKeyResolver.Resolve(table);

            Assert.Equal(DataKeySource.UniqueIndex, choice.Source);
            Assert.True(choice.IsFallback);
            Assert.Equal("IX_CL_ITEM_CODE", choice.IndexName);
            Assert.Contains("no primary key", choice.Reason);
            Assert.Contains("IX_CL_ITEM_CODE", choice.Reason);
        }

        [Fact]
        public void NullableUniqueIndexIsNotAKey()
        {
            TableSchema table = Sample.Table(
                "CL_ITEM",
                Sample.Column("CODE", "nvarchar", 100, true));
            IndexSchema unique = Sample.Index("IX_CL_ITEM_CODE", "CODE");
            unique.IsUnique = true;
            table.Indexes.Add(unique);

            DataKeyChoice choice = DataKeyResolver.Resolve(table);

            Assert.Equal(DataKeySource.None, choice.Source);
            Assert.False(choice.IsUsable);
        }

        [Fact]
        public void FilteredUniqueIndexIsNotAKey()
        {
            TableSchema table = Sample.Table(
                "CL_ITEM",
                Sample.Column("CODE", "nvarchar", 100));
            IndexSchema unique = Sample.Index("IX_CL_ITEM_CODE", "CODE");
            unique.IsUnique = true;
            unique.HasFilter = true;
            unique.FilterDefinition = "[CODE] IS NOT NULL";
            table.Indexes.Add(unique);

            DataKeyChoice choice = DataKeyResolver.Resolve(table);

            Assert.Equal(DataKeySource.None, choice.Source);
        }

        [Fact]
        public void NarrowestUniqueIndexWins()
        {
            TableSchema table = Sample.Table(
                "CL_ITEM",
                Sample.Column("A", "int"),
                Sample.Column("B", "int", 4, false, 2),
                Sample.Column("C", "int", 4, false, 3));
            IndexSchema wide = Sample.Index("IX_TWO", "A", "B");
            wide.IsUnique = true;
            table.Indexes.Add(wide);
            IndexSchema narrow = Sample.Index("IX_ONE", "C");
            narrow.IsUnique = true;
            table.Indexes.Add(narrow);

            DataKeyChoice choice = DataKeyResolver.Resolve(table);

            Assert.Equal("IX_ONE", choice.IndexName);
        }
    }
}
