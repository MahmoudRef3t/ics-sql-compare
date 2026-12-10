using System;
using SchemaCompare.Core.Data;
using SchemaCompare.Core.Model;
using Xunit;

namespace SchemaCompare.Core.Tests
{
    public class SqlValueLiteralTests
    {
        private static string Format(object value, string type, int maxLength = 100)
        {
            string literal;
            string reason;
            ColumnSchema column = Sample.Column("VALUE", type, maxLength);
            Assert.True(SqlValueLiteral.TryFormat(value, column, 1000, out literal, out reason), reason);
            return literal;
        }

        [Fact]
        public void UnicodeString_GetsNPrefixAndEscapedQuote()
        {
            Assert.Equal("N'أحمد''s shop'", Format("أحمد's shop", "nvarchar"));
        }

        [Fact]
        public void AnsiString_HasNoPrefix()
        {
            Assert.Equal("'ABC'", Format("ABC", "varchar"));
        }

        [Fact]
        public void NullIsWrittenAsNull()
        {
            Assert.Equal("NULL", Format(null, "nvarchar"));
            Assert.Equal("NULL", Format(DBNull.Value, "int"));
        }

        [Fact]
        public void NumbersUseInvariantText()
        {
            Assert.Equal("42", Format(42, "int"));
            Assert.Equal("1234.5", Format(1234.50m, "decimal"));
            Assert.Equal("CAST(1.5 AS float)", Format(1.5, "float"));
        }

        [Fact]
        public void BitBecomesOneOrZero()
        {
            Assert.Equal("1", Format(true, "bit"));
            Assert.Equal("0", Format(false, "bit"));
        }

        [Fact]
        public void DatesAndGuidsAreCast()
        {
            Assert.Equal("CAST('2026-12-10T08:30:52.000' AS datetime)", Format(new DateTime(2026, 12, 10, 8, 30, 52), "datetime"));
            Assert.Equal("CAST('2026-12-10T08:30:52.1234567' AS datetime2)", Format(new DateTime(2026, 12, 10, 8, 30, 52, 123).AddTicks(4567), "datetime2"));
            Assert.Equal("CAST('2026-12-10' AS date)", Format(new DateTime(2026, 12, 10), "date"));
            Assert.Equal(
                "CAST('7f3a1c88-9b40-4a1f-9a0e-2b1f2f5b9c11' AS uniqueidentifier)",
                Format(Guid.Parse("7f3a1c88-9b40-4a1f-9a0e-2b1f2f5b9c11"), "uniqueidentifier"));
        }

        [Fact]
        public void BinaryIsHex()
        {
            Assert.Equal("0x0102FF", Format(new byte[] { 1, 2, 255 }, "varbinary"));
        }

        [Fact]
        public void OversizedText_IsRefusedWithAReason()
        {
            string literal;
            string reason;
            ColumnSchema column = Sample.Column("VALUE", "nvarchar", 100);
            Assert.False(SqlValueLiteral.TryFormat(new string('x', 20), column, 10, out literal, out reason));
            Assert.Contains("longer than", reason);
        }

        [Fact]
        public void UnscriptableType_IsRefusedWithAReason()
        {
            string literal;
            string reason;
            ColumnSchema column = Sample.Column("VALUE", "sql_variant");
            Assert.False(SqlValueLiteral.TryFormat(TimeSpan.FromSeconds(1), column, 1000, out literal, out reason));
            Assert.Contains("not scripted", reason);
        }
    }
}
