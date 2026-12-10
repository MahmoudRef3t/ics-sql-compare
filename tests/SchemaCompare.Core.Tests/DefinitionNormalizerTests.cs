using SchemaCompare.Core.Compare;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class DefinitionNormalizerTests
    {
        private static readonly ComparisonOptions Defaults = new ComparisonOptions();

        [Fact]
        public void SetOptionsAndGoAreRemoved()
        {
            string left = "SET ANSI_NULLS ON\nSET QUOTED_IDENTIFIER ON\nGO\nCREATE VIEW dbo.v AS SELECT 1";
            string right = "CREATE VIEW dbo.v AS SELECT 1";

            Assert.Equal(DefinitionNormalizer.Normalize(right, Defaults), DefinitionNormalizer.Normalize(left, Defaults));
        }

        [Fact]
        public void CreateAndAlterHeadersCompareEqual()
        {
            Assert.Equal(
                DefinitionNormalizer.Normalize("CREATE PROCEDURE dbo.p AS SELECT 1", Defaults),
                DefinitionNormalizer.Normalize("ALTER PROCEDURE dbo.p AS SELECT 1", Defaults));
        }

        [Fact]
        public void WhitespaceRunsCollapse()
        {
            Assert.Equal(
                DefinitionNormalizer.Normalize("SELECT 1", Defaults),
                DefinitionNormalizer.Normalize("SELECT     1   ", Defaults));
        }

        [Fact]
        public void StrictMode_KeepsCase()
        {
            var strict = new ComparisonOptions { IgnoreCaseInDefinitions = false };

            Assert.NotEqual(
                DefinitionNormalizer.Normalize("SELECT 'a'", strict),
                DefinitionNormalizer.Normalize("SELECT 'A'", strict));
        }

        [Fact]
        public void Expressions_IgnoreRedundantParentheses()
        {
            Assert.Equal(
                DefinitionNormalizer.NormalizeExpression("(getdate())", Defaults),
                DefinitionNormalizer.NormalizeExpression("((getdate()))", Defaults));
        }

        [Fact]
        public void ChangedLineCount_CountsBothSides()
        {
            int changed = DefinitionNormalizer.CountChangedLines("a\nb\nc", "a\nx\nc", Defaults);

            Assert.Equal(1, changed);
        }
    }
}
