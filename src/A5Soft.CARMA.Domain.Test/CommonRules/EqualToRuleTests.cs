using System;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    public class EqualToRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Theory]
        [InlineData("abc", "abc", "")]
        [InlineData("abc", "ABC", "EqualTo:Text:Text Ref")]
        [InlineData(null, "", "")]
        [InlineData("abc", null, "EqualTo:Text:Text Ref")]
        public void Strings_CurrentCultureComparison_NullReadsEmpty(string value, string reference, string expected)
        {
            Assert.Equal(expected, _context.Message(new CrEqual { Text = value, TextRef = reference }, nameof(CrEqual.Text)));
        }

        [Fact]
        public void Strings_OrdinalIgnoreCase()
        {
            Assert.Equal(string.Empty,
                _context.Message(new CrEqual { TextIgnoreCase = "abc", TextRef = "ABC" }, nameof(CrEqual.TextIgnoreCase)));
        }

        [Fact]
        public void Numbers_NullReadsZero_ComparedRounded()
        {
            Assert.Equal(string.Empty, _context.Message(new CrEqual { Number = null, NumberRef = 0m }, nameof(CrEqual.Number)));
            Assert.Equal(string.Empty, _context.Message(new CrEqual { Number = null, NumberRef = null }, nameof(CrEqual.Number)));
            Assert.Equal(string.Empty, _context.Message(new CrEqual { Number = 1.004m, NumberRef = 1m }, nameof(CrEqual.Number)));
            Assert.Equal("EqualTo:Number:Number Ref", _context.Message(new CrEqual { Number = 1.01m, NumberRef = 1m }, nameof(CrEqual.Number)));
        }

        [Fact]
        public void Dates_NullEqualsNull()
        {
            Assert.Equal(string.Empty, _context.Message(new CrEqual { Date = null, DateRef = null }, nameof(CrEqual.Date)));
        }

        [Fact]
        public void Dates_NullVersusValue_Broken()
        {
            Assert.Equal("EqualTo:Date:Date Ref", _context.Message(new CrEqual { Date = null, DateRef = DateTime.Today }, nameof(CrEqual.Date)));
            Assert.Equal("EqualTo:Date:Date Ref", _context.Message(new CrEqual { Date = DateTime.Today, DateRef = null }, nameof(CrEqual.Date)));
        }

        [Fact]
        public void Dates_ValueVersusValue_TimeCounts()
        {
            var day = new DateTime(2026, 3, 1, 8, 0, 0);

            Assert.Equal(string.Empty, _context.Message(new CrEqual { Date = day, DateRef = day }, nameof(CrEqual.Date)));
            Assert.Equal("EqualTo:Date:Date Ref", _context.Message(new CrEqual { Date = day.AddHours(1), DateRef = day }, nameof(CrEqual.Date)));
        }

        [Fact]
        public void NaN_EqualsNothing()
        {
            Assert.Equal("EqualTo:Double:Double Ref",
                _context.Message(new CrEqual { Double = double.NaN, DoubleRef = double.NaN }, nameof(CrEqual.Double)));
            Assert.Equal(string.Empty, _context.Message(new CrEqual { Double = 2.001, DoubleRef = 2 }, nameof(CrEqual.Double)));
        }
    }
}
