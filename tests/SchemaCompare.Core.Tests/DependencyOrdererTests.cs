using System.Collections.Generic;
using SchemaCompare.Core.Model;
using SchemaCompare.Core.Script;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class DependencyOrdererTests
    {
        [Fact]
        public void Creation_PutsDependenciesFirst()
        {
            var view = Sample.Module(ObjectKind.View, "vw_Balance", "CREATE VIEW dbo.vw_Balance AS SELECT 1", "dbo.fn_Tax");
            var function = Sample.Module(ObjectKind.ScalarFunction, "fn_Tax", "CREATE FUNCTION dbo.fn_Tax() RETURNS int AS BEGIN RETURN 1 END");

            List<ProgrammableObjectSchema> ordered = DependencyOrderer.OrderForCreation(new[] { view, function });

            Assert.Equal("fn_Tax", ordered[0].Name);
            Assert.Equal("vw_Balance", ordered[1].Name);
        }

        [Fact]
        public void Drop_IsTheReverseOfCreation()
        {
            var view = Sample.Module(ObjectKind.View, "vw_Balance", "x", "dbo.fn_Tax");
            var function = Sample.Module(ObjectKind.ScalarFunction, "fn_Tax", "y");

            List<ProgrammableObjectSchema> ordered = DependencyOrderer.OrderForDrop(new[] { function, view });

            Assert.Equal("vw_Balance", ordered[0].Name);
            Assert.Equal("fn_Tax", ordered[1].Name);
        }

        [Fact]
        public void Cycles_DoNotThrowAndStayDeterministic()
        {
            var first = Sample.Module(ObjectKind.StoredProcedure, "sp_A", "a", "dbo.sp_B");
            var second = Sample.Module(ObjectKind.StoredProcedure, "sp_B", "b", "dbo.sp_A");

            List<ProgrammableObjectSchema> ordered = DependencyOrderer.OrderForCreation(new[] { first, second });

            Assert.Equal(2, ordered.Count);
            Assert.Equal("sp_A", ordered[0].Name);
            Assert.Equal("sp_B", ordered[1].Name);
        }

        [Fact]
        public void UnknownDependencies_AreIgnored()
        {
            var procedure = Sample.Module(ObjectKind.StoredProcedure, "sp_A", "a", "dbo.does_not_exist");

            List<ProgrammableObjectSchema> ordered = DependencyOrderer.OrderForCreation(new[] { procedure });

            Assert.Single(ordered);
            Assert.Equal("sp_A", ordered[0].Name);
        }
    }
}
