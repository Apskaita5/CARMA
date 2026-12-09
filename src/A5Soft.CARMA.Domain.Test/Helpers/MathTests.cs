using System;
using A5Soft.CARMA.Domain.Math;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Helpers
{
    public class MathTests
    {
        [Theory]
        [InlineData(1.005, 2, 1.01)]
        [InlineData(2.675, 2, 2.68)]
        [InlineData(-1.005, 2, -1.01)]
        [InlineData(0.125, 2, 0.13)]
        [InlineData(1.5, 0, 2)]
        public void AccountingRound_Double_AsTheDecimalItReadsAs(double value, int digits, double expected)
        {
            Assert.Equal(expected, value.AccountingRound(digits));
        }

        [Fact]
        public void AccountingRound_Double_BeyondTheLimitUnchanged()
        {
            Assert.Equal(1e17, 1e17.AccountingRound(2));
            Assert.Equal(-1.234e16, (-1.234e16).AccountingRound(2));
        }

        [Fact]
        public void AccountingRound_Double_NaNInfinityAndBadDigitsThrow()
        {
            Assert.Throws<ArgumentException>(() => double.NaN.AccountingRound(2));
            Assert.Throws<ArgumentException>(() => double.NegativeInfinity.AccountingRound(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => 1.0.AccountingRound(16));
            Assert.Throws<ArgumentOutOfRangeException>(() => 1.0.AccountingRound(-1));
        }

        [Fact]
        public void AccountingRound_Decimal_AwayFromZero()
        {
            Assert.Equal(1.01m, 1.005m.AccountingRound(2));
            Assert.Equal(-1.01m, (-1.005m).AccountingRound(2));
            Assert.Equal(3m, 2.5m.AccountingRound(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => 1m.AccountingRound(29));
        }

        [Theory]
        [InlineData(1.0, 1.0009, true, false)]
        [InlineData(1.0011, 1.0, false, true)]
        [InlineData(1.0, 1.0011, false, false)]
        public void EqualsToAndGreaterThan_RoundOrder_NeverBoth(double value, double other, bool equal, bool greater)
        {
            Assert.Equal(equal, value.EqualsTo(other, 2));
            Assert.Equal(greater, value.GreaterThan(other, 2));
            Assert.False(value.EqualsTo(other, 2) && value.GreaterThan(other, 2));
        }

        [Fact]
        public void EqualsToAndGreaterThan_EpsilonOverloads()
        {
            Assert.True(1.0.EqualsTo(1.0));
            Assert.False(1.0.EqualsTo(1.0000001));
            Assert.True(1.0.EqualsTo(1.05, 0.1));
            Assert.True(1.2.GreaterThan(1.0, 0.1));
            Assert.False(1.05.GreaterThan(1.0, 0.1));
            Assert.True(1.0000001.GreaterThan(1.0));
        }

        [Fact]
        public void Comparisons_NaNOrInfinity_Throw()
        {
            Assert.Throws<ArgumentException>(() => double.NaN.EqualsTo(1.0, 2));
            Assert.Throws<ArgumentException>(() => 1.0.GreaterThan(double.PositiveInfinity, 2));
            Assert.Throws<ArgumentException>(() => 1.0.EqualsTo(double.NaN));
            Assert.Throws<ArgumentException>(() => double.NaN.GreaterThan(1.0, 0.1));
        }
    }
}
