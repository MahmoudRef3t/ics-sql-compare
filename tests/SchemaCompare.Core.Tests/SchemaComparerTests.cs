using System.Collections.Generic;
using SchemaCompare.Core.Compare;
using SchemaCompare.Core.Model;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class SchemaComparerTests
    {
        private static ObjectDifference Find(SchemaComparisonResult result, string name)
        {
            foreach (ObjectDifference difference in result.Differences)
            {
                if (string.Equals(difference.Key.Name, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return difference;
                }
            }

            return null;
        }

        [Fact]
        public void IdenticalDatabases_ProduceNoChanges()
        {
            DatabaseSchema source = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int")));
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int")));

            SchemaComparisonResult result = new SchemaComparer().Compare(source, target);

            Assert.False(result.HasChanges);
            Assert.Equal(0, result.ChangeCount);
        }

        [Fact]
        public void AddedColumn_IsReportedAsAddWithDefinition()
        {
            DatabaseSchema source = Sample.Database(Sample.Table(
                "CL_DIST",
                Sample.Column("CUST_NO", "int", 4, false, 1),
                Sample.Column("PHONE", "varchar", 20, true, 2)));
            DatabaseSchema target = Sample.Database(Sample.Table(
                "CL_DIST",
                Sample.Column("CUST_NO", "int", 4, false, 1)));

            SchemaComparisonResult result = new SchemaComparer().Compare(source, target);
            ObjectDifference difference = Find(result, "CL_DIST");

            Assert.Equal(DifferenceKind.Modified, difference.Kind);
            ChangeDetail detail = difference.Details.Find(d => d.Name == "PHONE");
            Assert.NotNull(detail);
            Assert.Equal(ChangeType.Add, detail.Type);
            Assert.Contains("varchar(20)", detail.SourceValue);
        }

        [Fact]
        public void WidenedColumn_IsReportedAsTypeChange()
        {
            DatabaseSchema source = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NAME", "nvarchar", 300)));
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NAME", "nvarchar", 200)));

            SchemaComparisonResult result = new SchemaComparer().Compare(source, target);
            ObjectDifference difference = Find(result, "CL_DIST");

            ChangeDetail detail = difference.Details.Find(d => d.Property == "Type");
            Assert.NotNull(detail);
            Assert.Equal("nvarchar(150)", detail.SourceValue);
            Assert.Equal("nvarchar(100)", detail.TargetValue);
        }

        [Fact]
        public void NullabilityChange_IsReportedSeparatelyFromType()
        {
            DatabaseSchema source = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NAME", "nvarchar", 200, true)));
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CUST_NAME", "nvarchar", 200, false)));

            ObjectDifference difference = Find(new SchemaComparer().Compare(source, target), "CL_DIST");

            Assert.NotNull(difference.Details.Find(d => d.Property == "Nullability"));
            Assert.Null(difference.Details.Find(d => d.Property == "Type"));
        }

        [Fact]
        public void EquivalentDefaultExpressions_AreNotADifference()
        {
            DatabaseSchema source = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CREATED_AT", "datetime", 8, false, 1, 0, 0, "(getdate())")));
            DatabaseSchema target = Sample.Database(Sample.Table("CL_DIST", Sample.Column("CREATED_AT", "datetime", 8, false, 1, 0, 0, "((getdate()))")));

            SchemaComparisonResult result = new SchemaComparer().Compare(source, target);

            Assert.False(result.HasChanges);
        }

        [Fact]
        public void MissingIndex_IsReportedOnTheTable()
        {
            TableSchema sourceTable = Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int"));
            sourceTable.Indexes.Add(Sample.Index("IX_CL_DIST_CUST_NO", "CUST_NO"));
            TableSchema targetTable = Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int"));

            ObjectDifference difference = Find(new SchemaComparer().Compare(Sample.Database(sourceTable), Sample.Database(targetTable)), "CL_DIST");

            ChangeDetail detail = difference.Details.Find(d => d.Scope == ChangeScope.Index);
            Assert.NotNull(detail);
            Assert.Equal(ChangeType.Add, detail.Type);
            Assert.Equal("IX_CL_DIST_CUST_NO", detail.Name);
        }

        [Fact]
        public void ChangedIndexKeyColumns_IsReportedAsModify()
        {
            TableSchema sourceTable = Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int"), Sample.Column("CUST_NAME", "nvarchar", 200));
            sourceTable.Indexes.Add(Sample.Index("IX_CL_DIST_NAME", "CUST_NAME"));
            TableSchema targetTable = Sample.Table("CL_DIST", Sample.Column("CUST_NO", "int"), Sample.Column("CUST_NAME", "nvarchar", 200));
            targetTable.Indexes.Add(Sample.Index("IX_CL_DIST_NAME", "CUST_NO"));

            ObjectDifference difference = Find(new SchemaComparer().Compare(Sample.Database(sourceTable), Sample.Database(targetTable)), "CL_DIST");

            ChangeDetail detail = difference.Details.Find(d => d.Scope == ChangeScope.Index);
            Assert.Equal(ChangeType.Modify, detail.Type);
            Assert.Equal("KeyColumns", detail.Property);
        }

        [Fact]
        public void ObjectOnlyInSource_IsSourceOnly()
        {
            DatabaseSchema source = Sample.Database(Sample.Table("CL_DIST_LOG", Sample.Column("ID", "int")));
            DatabaseSchema target = Sample.Database();

            ObjectDifference difference = Find(new SchemaComparer().Compare(source, target), "CL_DIST_LOG");

            Assert.Equal(DifferenceKind.SourceOnly, difference.Kind);
        }

        [Fact]
        public void WhitespaceAndSetOptionsInDefinition_AreIgnored()
        {
            DatabaseSchema source = Sample.Database();
            source.ProgrammableObjects.Add(Sample.Module(
                ObjectKind.View,
                "vw_CustomerBalance",
                "SET ANSI_NULLS ON\nGO\nCREATE VIEW dbo.vw_CustomerBalance AS\nSELECT   CUST_NO, BALANCE\nFROM dbo.CL_DIST\n"));
            DatabaseSchema target = Sample.Database();
            target.ProgrammableObjects.Add(Sample.Module(
                ObjectKind.View,
                "vw_CustomerBalance",
                "SET ANSI_NULLS ON\nSET QUOTED_IDENTIFIER ON\nGO\nALTER VIEW dbo.vw_CustomerBalance AS SELECT CUST_NO, BALANCE FROM dbo.CL_DIST"));

            SchemaComparisonResult result = new SchemaComparer().Compare(source, target);

            Assert.False(result.HasChanges);
        }

        [Fact]
        public void ChangedDefinition_ReportsChangedLineCount()
        {
            DatabaseSchema source = Sample.Database();
            source.ProgrammableObjects.Add(Sample.Module(ObjectKind.StoredProcedure, "sp_GetDistList", "CREATE PROCEDURE dbo.sp_GetDistList AS\nSELECT 1\nSELECT 2\n"));
            DatabaseSchema target = Sample.Database();
            target.ProgrammableObjects.Add(Sample.Module(ObjectKind.StoredProcedure, "sp_GetDistList", "CREATE PROCEDURE dbo.sp_GetDistList AS\nSELECT 1\nSELECT 3\n"));

            ObjectDifference difference = Find(new SchemaComparer().Compare(source, target), "sp_GetDistList");

            Assert.Equal(DifferenceKind.Modified, difference.Kind);
            Assert.NotNull(difference.Details.Find(d => d.Property == "Definition"));
        }

        [Fact]
        public void CaseSensitiveDefinitions_CanBeComparedStrictly()
        {
            DatabaseSchema source = Sample.Database();
            source.ProgrammableObjects.Add(Sample.Module(ObjectKind.StoredProcedure, "sp_X", "CREATE PROCEDURE dbo.sp_X AS SELECT 'a'"));
            DatabaseSchema target = Sample.Database();
            target.ProgrammableObjects.Add(Sample.Module(ObjectKind.StoredProcedure, "sp_X", "CREATE PROCEDURE dbo.sp_X AS SELECT 'A'"));

            var options = new ComparisonOptions { IgnoreCaseInDefinitions = false };
            SchemaComparisonResult result = new SchemaComparer(options).Compare(source, target);

            Assert.True(result.HasChanges);
        }
    }
}
