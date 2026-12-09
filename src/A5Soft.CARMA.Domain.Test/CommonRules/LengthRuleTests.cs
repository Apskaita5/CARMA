using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    public class LengthRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Theory]
        [InlineData("abcde", "")]
        [InlineData("abcdef", "MaxLength:Max:5")]
        [InlineData("abc       ", "MaxLength:Max:5")]
        [InlineData("          ", "MaxLength:Max:5")]
        [InlineData(null, "")]
        public void MaxLength_UntrimmedLength(string value, string expected)
        {
            Assert.Equal(expected, _context.Message(new CrLength { Max = value }, nameof(CrLength.Max)));
        }

        [Theory]
        [InlineData(" ab ", "MinLength:Min:3")]
        [InlineData("abc", "")]
        [InlineData("   ", "")]
        [InlineData(null, "")]
        public void MinLength_TrimmedLength_BlankNotChecked(string value, string expected)
        {
            Assert.Equal(expected, _context.Message(new CrLength { Min = value }, nameof(CrLength.Min)));
        }

        [Theory]
        [InlineData("abcd", "")]
        [InlineData("abc", "ExactLength:Exact")]
        [InlineData("abcde", "ExactLength:Exact")]
        [InlineData("abcd ", "ExactLength:Exact")]
        [InlineData("", "")]
        public void ExactLength_UntrimmedLength_EmptyNotSet(string value, string expected)
        {
            Assert.Equal(expected, _context.Message(new CrLength { Exact = value }, nameof(CrLength.Exact)));
        }
    }
}
