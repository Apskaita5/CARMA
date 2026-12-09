using System;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    // GreaterThan and LessThan
    public class CompareRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Theory]
        [InlineData(5, 4, "")]
        [InlineData(5, 5, "Int Gt > Int Ref")]
        [InlineData(5, 6, "Int Gt > Int Ref")]
        public void GreaterThan_Int_EqualIsBroken(int value, int reference, string expected)
        {
            Assert.Equal(expected, _context.Message(new CrCompare { IntGt = value, IntRef = reference }, nameof(CrCompare.IntGt)));
        }

        [Fact]
        public void LessThan_AndEqualValuesAreValid()
        {
            Assert.Equal(string.Empty, _context.Message(new CrCompare { IntLt = 4, IntRef = 5 }, nameof(CrCompare.IntLt)));
            Assert.Equal("LessThan:Int Lt:Int Ref", _context.Message(new CrCompare { IntLt = 5, IntRef = 5 }, nameof(CrCompare.IntLt)));
            Assert.Equal(string.Empty, _context.Message(new CrCompare { IntGe = 5, IntRef = 5 }, nameof(CrCompare.IntGe)));
        }

        [Fact]
        public void Decimal_ComparedRounded()
        {
            Assert.Equal("Dec Gt > Dec Ref", _context.Message(new CrCompare { DecGt = 1.004m, DecRef = 1m }, nameof(CrCompare.DecGt)));
            Assert.Equal(string.Empty, _context.Message(new CrCompare { DecGt = 1.005m, DecRef = 1m }, nameof(CrCompare.DecGt)));
        }

        [Fact]
        public void DateTime_DateOnlyUnlessEvaluateTime()
        {
            var morning = new DateTime(2026, 3, 1, 8, 0, 0);
            var evening = new DateTime(2026, 3, 1, 20, 0, 0);

            Assert.Equal("Date Gt > Date Ref", _context.Message(new CrCompare { DateGt = evening, DateRef = morning }, nameof(CrCompare.DateGt)));
            Assert.Equal(string.Empty, _context.Message(new CrCompare { TimeGt = evening, DateRef = morning }, nameof(CrCompare.TimeGt)));
            Assert.Equal(string.Empty, _context.Message(new CrCompare { DateGt = morning.AddDays(1), DateRef = evening }, nameof(CrCompare.DateGt)));
        }

        [Fact]
        public void DateTimeOffset_ComparedAsPointsInTime()
        {
            var utcNoon = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);
            var sameInVilnius = new DateTimeOffset(2026, 3, 1, 14, 0, 0, TimeSpan.FromHours(2));

            Assert.Equal("LessThan:Offset Lt:Offset Ref",
                _context.Message(new CrCompare { OffsetLt = sameInVilnius, OffsetRef = utcNoon }, nameof(CrCompare.OffsetLt)));
            Assert.Equal(string.Empty,
                _context.Message(new CrCompare { OffsetLt = sameInVilnius.AddMinutes(-1), OffsetRef = utcNoon }, nameof(CrCompare.OffsetLt)));
        }

        [Fact]
        public void NullOnEitherSide_ValidByDefault()
        {
            Assert.Equal(string.Empty, _context.Message(new CrCompare { NullDateGt = null, NullDateRef = DateTime.Today }, nameof(CrCompare.NullDateGt)));
            Assert.Equal(string.Empty, _context.Message(new CrCompare { NullDateGt = DateTime.Today, NullDateRef = null }, nameof(CrCompare.NullDateGt)));
        }

        [Fact]
        public void NullNotValid_NullDateBroken_NullNumberReadsZero()
        {
            Assert.Equal("Strict Date Gt > Null Date Ref",
                _context.Message(new CrCompare { StrictDateGt = DateTime.Today, NullDateRef = null }, nameof(CrCompare.StrictDateGt)));
            Assert.Equal("Strict Date Gt > Null Date Ref",
                _context.Message(new CrCompare { StrictDateGt = null, NullDateRef = DateTime.Today }, nameof(CrCompare.StrictDateGt)));
            Assert.Equal(string.Empty,
                _context.Message(new CrCompare { StrictIntGt = 1, NullIntRef = null }, nameof(CrCompare.StrictIntGt)));
            Assert.Equal("Strict Int Gt > Null Int Ref",
                _context.Message(new CrCompare { StrictIntGt = null, NullIntRef = null }, nameof(CrCompare.StrictIntGt)));
        }

        [Fact]
        public void NaNOnEitherSide_Broken()
        {
            Assert.Equal("Double Gt > Double Ref", _context.Message(new CrCompare { DoubleGt = double.NaN, DoubleRef = 1 }, nameof(CrCompare.DoubleGt)));
            Assert.Equal("Double Gt > Double Ref", _context.Message(new CrCompare { DoubleGt = 2, DoubleRef = double.NaN }, nameof(CrCompare.DoubleGt)));
            Assert.Equal(string.Empty, _context.Message(new CrCompare { DoubleGt = 2, DoubleRef = 1 }, nameof(CrCompare.DoubleGt)));
        }
    }
}
