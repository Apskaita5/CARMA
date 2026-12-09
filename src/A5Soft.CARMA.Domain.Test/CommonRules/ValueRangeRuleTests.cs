using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    [Collection("Culture")]
    public class ValueRangeRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private string Of(CrRange poco, string property)
        {
            using (new CultureScope("en-US")) return _context.Message(poco, property);
        }

        [Theory]
        [InlineData(10, "")]
        [InlineData(20, "")]
        [InlineData(9, "Int min 10")]
        [InlineData(21, "Int max 20")]
        public void Int_AtBelowAboveTheLimits(int value, string expected)
        {
            Assert.Equal(expected, Of(new CrRange { Int = value }, nameof(CrRange.Int)));
        }

        [Fact]
        public void LongDecimalDouble_OutsideBroken()
        {
            Assert.Equal("Long max 20", Of(new CrRange { Long = 21 }, nameof(CrRange.Long)));
            Assert.Equal("Decimal min 10", Of(new CrRange { Decimal = 9.99m }, nameof(CrRange.Decimal)));
            Assert.Equal(string.Empty, Of(new CrRange { Decimal = 9.995m }, nameof(CrRange.Decimal)));
            Assert.Equal("Double max 20", Of(new CrRange { Double = 20.01 }, nameof(CrRange.Double)));
            Assert.Equal(string.Empty, Of(new CrRange { Double = 20.004 }, nameof(CrRange.Double)));
        }

        [Fact]
        public void NaNAndInfinity_Broken()
        {
            Assert.Equal("Double min 10; Double max 20", Of(new CrRange { Double = double.NaN }, nameof(CrRange.Double)));
            Assert.Equal("Double min 10; Double max 20", Of(new CrRange { Double = double.PositiveInfinity }, nameof(CrRange.Double)));
        }

        [Fact]
        public void DecimalLimit_RoundedAsCompared()
        {
            Assert.Equal(string.Empty, Of(new CrRange { Rounded = 10.005m }, nameof(CrRange.Rounded)));
            Assert.Equal("Rounded min 10.01", Of(new CrRange { Rounded = 10.004m }, nameof(CrRange.Rounded)));
        }

        [Fact]
        public void FractionalLimitOnAnInteger_EffectiveBoundShown()
        {
            Assert.Equal("Fractional min 1", Of(new CrRange { Fractional = 0 }, nameof(CrRange.Fractional)));
            Assert.Equal("Fractional max 10", Of(new CrRange { Fractional = 11 }, nameof(CrRange.Fractional)));
        }

        [Fact]
        public void NullNullable_Valid()
        {
            Assert.Equal(string.Empty, Of(new CrRange { Nullable = null }, nameof(CrRange.Nullable)));
            Assert.Equal("Nullable min 10", Of(new CrRange { Nullable = 1 }, nameof(CrRange.Nullable)));
        }

        [Fact]
        public void LimitFormatted_PerCulture()
        {
            using (new CultureScope("lt-LT"))
                Assert.Equal("Big max 1 000 000", _context.Message(new CrRange { Big = 2000000m }, nameof(CrRange.Big))
                    .Replace(' ', ' '));
            using (new CultureScope("en-US"))
                Assert.Equal("Big max 1,000,000", _context.Message(new CrRange { Big = 2000000m }, nameof(CrRange.Big)));
        }
    }
}
