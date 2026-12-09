using System;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    // the value helpers are internal: their branches are reached through the rules that use them
    [Collection("Culture")]
    public class ValueHelpersTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private bool IsBroken(object poco, string property) => _context.Message(poco, property).Length > 0;

        [Fact]
        public void IsValidValue_UnsignedIntegers_ZeroBroken()
        {
            Assert.True(IsBroken(new CrValueTypes { UInt = 0 }, nameof(CrValueTypes.UInt)));
            Assert.False(IsBroken(new CrValueTypes { UInt = 1 }, nameof(CrValueTypes.UInt)));
            Assert.True(IsBroken(new CrValueTypes { UShort = 0 }, nameof(CrValueTypes.UShort)));
            Assert.True(IsBroken(new CrValueTypes { Byte = 0 }, nameof(CrValueTypes.Byte)));
            Assert.False(IsBroken(new CrValueTypes { Byte = 255 }, nameof(CrValueTypes.Byte)));
        }

        [Fact]
        public void IsValidValue_SignedSmallIntegers_NegativePerAllowNegative()
        {
            Assert.True(IsBroken(new CrValueTypes { SByte = -1 }, nameof(CrValueTypes.SByte)));
            Assert.False(IsBroken(new CrValueTypes { Short = -1 }, nameof(CrValueTypes.Short)));
            Assert.True(IsBroken(new CrValueTypes { Short = 0 }, nameof(CrValueTypes.Short)));
        }

        [Fact]
        public void IsValidValue_Float_RoundedNaNBroken()
        {
            Assert.True(IsBroken(new CrValueTypes { Float = 0.004f }, nameof(CrValueTypes.Float)));
            Assert.False(IsBroken(new CrValueTypes { Float = 0.01f }, nameof(CrValueTypes.Float)));
            Assert.True(IsBroken(new CrValueTypes { Float = float.NaN }, nameof(CrValueTypes.Float)));
        }

        [Fact]
        public void IsValidValue_SmallKey_PositiveOnly()
        {
            Assert.True(IsBroken(new CrValueTypes { SmallKey = 0 }, nameof(CrValueTypes.SmallKey)));
            Assert.False(IsBroken(new CrValueTypes { SmallKey = 2 }, nameof(CrValueTypes.SmallKey)));
        }

        [Fact]
        public void IsSupportedKeyType_DateIsNoKey_Violation()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => _context.Engine(typeof(CrKeyOnDate)));

            Assert.Contains("Date: [AtLeastOneRequired] is a key reference, but DateTime is not a key type", ex.Message);
            Assert.Contains("is a key reference, but Other (DateTime) is not of a key type", ex.Message);
        }

        [Fact]
        public void CommonType_PropertyAndReferenceOfDifferentTypes_Violation()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => _context.Engine(typeof(CrMixedTypes)));

            Assert.Contains("Value: [GreaterThan] compares with Reference (Int64), which is not of the same type as the " +
                "property (Int32)", ex.Message);
        }

        [Fact]
        public void CompareToLimit_DecimalAgainstADoubleLimit_Exact()
        {
            using (new CultureScope("en-US"))
            {
                Assert.Equal(string.Empty, _context.Message(new CrValueTypes { Tenth = 0.1m }, nameof(CrValueTypes.Tenth)));
                Assert.Equal("Tenth min 0.1", _context.Message(new CrValueTypes { Tenth = 0.09m }, nameof(CrValueTypes.Tenth)));
            }
        }

        [Fact]
        public void CompareToLimit_FloatRounded()
        {
            using (new CultureScope("en-US"))
            {
                Assert.Equal(string.Empty, _context.Message(new CrValueTypes { FloatMax = 1.504f }, nameof(CrValueTypes.FloatMax)));
                Assert.Equal("Float Max max 1.5", _context.Message(new CrValueTypes { FloatMax = 1.51f }, nameof(CrValueTypes.FloatMax)));
            }
        }

        [Fact]
        public void CompareToLimit_UlongBeyondLong_NoOverflow()
        {
            Assert.False(IsBroken(new CrValueTypes { Huge = ulong.MaxValue }, nameof(CrValueTypes.Huge)));
        }

        [Fact]
        public void CompareValues_Long_ByIComparable()
        {
            Assert.True(IsBroken(new CrValueTypes { LongGt = 1, LongRef = long.MaxValue }, nameof(CrValueTypes.LongGt)));
            Assert.False(IsBroken(new CrValueTypes { LongGt = long.MaxValue, LongRef = 1 }, nameof(CrValueTypes.LongGt)));
        }

        [Fact]
        public void ValuesEqual_OtherTypes_ByEquals()
        {
            var id = Guid.NewGuid();

            Assert.False(IsBroken(new CrValueTypes { GuidEq = id, GuidRef = id }, nameof(CrValueTypes.GuidEq)));
            Assert.True(IsBroken(new CrValueTypes { GuidEq = id, GuidRef = Guid.NewGuid() }, nameof(CrValueTypes.GuidEq)));
        }

        [Fact]
        public void FormatLimit_DigitsShownOnlyAsNeeded()
        {
            using (new CultureScope("lt-LT"))
                Assert.Equal("Tenth min 0,1", _context.Message(new CrValueTypes { Tenth = 0m }, nameof(CrValueTypes.Tenth)));
        }
    }
}
