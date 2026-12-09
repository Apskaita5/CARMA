using System;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    public class SamePeriodRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();
        private readonly TestSamePeriodRule _rule;

        public SamePeriodRuleTests()
        {
            _rule = new TestSamePeriodRule(_context.Clock);
            _context.WithRule<ISamePeriodRule>(_rule);
        }

        private string Of(DateTime value, DateTime reference, string property)
        {
            var poco = new CrPeriods { Ref = reference };
            typeof(CrPeriods).GetProperty(property).SetValue(poco, value);
            return _context.Message(poco, property);
        }

        [Fact]
        public void Day_SameDateAnyTime_NextDayBroken()
        {
            Assert.Equal(string.Empty, Of(new DateTime(2026, 3, 1, 23, 0, 0), new DateTime(2026, 3, 1, 1, 0, 0), nameof(CrPeriods.Day)));
            Assert.Equal("SamePeriod:Day:Ref:Day", Of(new DateTime(2026, 3, 2), new DateTime(2026, 3, 1), nameof(CrPeriods.Day)));
        }

        [Fact]
        public void Week_TheTenantsFirstDay()
        {
            var sunday = new DateTime(2026, 3, 1);
            var monday = new DateTime(2026, 3, 2);

            Assert.Equal("SamePeriod:Week:Ref:Week", Of(monday, sunday, nameof(CrPeriods.Week)));
            _rule.FirstDayOfWeek = DayOfWeek.Sunday;
            Assert.Equal(string.Empty, Of(monday, sunday, nameof(CrPeriods.Week)));
        }

        [Fact]
        public void Month_LastAndFirstDay()
        {
            Assert.Equal(string.Empty, Of(new DateTime(2026, 3, 31), new DateTime(2026, 3, 1), nameof(CrPeriods.Month)));
            Assert.Equal("SamePeriod:Month:Ref:Month", Of(new DateTime(2026, 4, 1), new DateTime(2026, 3, 31), nameof(CrPeriods.Month)));
        }

        [Fact]
        public void QuarterHalfYearAndYear_FiscalYearFromJuly()
        {
            _rule.FirstMonthOfYear = 7;

            Assert.Equal(string.Empty, Of(new DateTime(2026, 9, 30), new DateTime(2026, 7, 1), nameof(CrPeriods.Quarter)));
            Assert.Equal("SamePeriod:Quarter:Ref:Quarter", Of(new DateTime(2026, 10, 1), new DateTime(2026, 7, 1), nameof(CrPeriods.Quarter)));
            Assert.Equal(string.Empty, Of(new DateTime(2026, 12, 31), new DateTime(2026, 7, 1), nameof(CrPeriods.HalfYear)));
            Assert.Equal("SamePeriod:Half Year:Ref:HalfYear", Of(new DateTime(2027, 1, 1), new DateTime(2026, 7, 1), nameof(CrPeriods.HalfYear)));
            Assert.Equal(string.Empty, Of(new DateTime(2027, 6, 30), new DateTime(2026, 7, 1), nameof(CrPeriods.Year)));
            Assert.Equal("SamePeriod:Year:Ref:Year", Of(new DateTime(2027, 7, 1), new DateTime(2027, 6, 30), nameof(CrPeriods.Year)));
        }

        [Fact]
        public void GetPeriodStart_CalendarAndFiscal()
        {
            Assert.Equal(new DateTime(2026, 4, 1), SamePeriodRuleBase.GetPeriodStart(new DateTime(2026, 6, 30), DatePeriod.Quarter, 1, DayOfWeek.Monday));
            Assert.Equal(new DateTime(2025, 7, 1), SamePeriodRuleBase.GetPeriodStart(new DateTime(2026, 6, 30), DatePeriod.Year, 7, DayOfWeek.Monday));
            Assert.Equal(new DateTime(2026, 2, 23), SamePeriodRuleBase.GetPeriodStart(new DateTime(2026, 3, 1, 15, 0, 0), DatePeriod.Week, 1, DayOfWeek.Monday));
            Assert.Throws<ArgumentOutOfRangeException>(() => SamePeriodRuleBase.GetPeriodStart(DateTime.Today, DatePeriod.Year, 0, DayOfWeek.Monday));
        }

        [Fact]
        public void DateTimeOffset_ConvertedToBusinessTime()
        {
            var vilnius = new DomainTestContext(clock: TestClock.Vilnius());
            vilnius.WithRule<ISamePeriodRule>(new TestSamePeriodRule(vilnius.Clock));
            var poco = new CrPeriods
            {
                OffsetRef = new DateTimeOffset(2026, 3, 1, 22, 30, 0, TimeSpan.Zero),   // 00:30 on the 2nd in Vilnius
                OffsetDay = new DateTimeOffset(2026, 3, 2, 10, 0, 0, TimeSpan.Zero)
            };

            Assert.Equal(string.Empty, vilnius.Message(poco, nameof(CrPeriods.OffsetDay)));
            Assert.Equal("SamePeriod:Offset Day:Offset Ref:Day", _context.Message(poco, nameof(CrPeriods.OffsetDay)));
        }

        [Fact]
        public void NullOnEitherSide_Skipped()
        {
            Assert.Equal(string.Empty, _context.Message(new CrPeriods { OffsetDay = DateTimeOffset.UtcNow, OffsetRef = null },
                nameof(CrPeriods.OffsetDay)));
            Assert.Equal(string.Empty, _context.Message(new CrPeriods { OffsetDay = null, OffsetRef = DateTimeOffset.UtcNow },
                nameof(CrPeriods.OffsetDay)));
        }

        [Fact]
        public void ImplementationReturningMonth13_Throws()
        {
            _rule.FirstMonthOfYear = 13;

            var ex = Assert.Throws<InvalidOperationException>(
                () => Of(new DateTime(2026, 3, 2), new DateTime(2026, 3, 1), nameof(CrPeriods.Year)));

            Assert.Contains($"{typeof(TestSamePeriodRule).FullName}.GetFirstMonthOfYear returned 13: must be from 1 to 12",
                ex.Message);
        }
    }
}
