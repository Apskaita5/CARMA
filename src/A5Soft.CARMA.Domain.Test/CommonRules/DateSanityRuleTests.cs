using System;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    // DateSanity, against the test clock: 2026-12-05 12:00 UTC
    public class DateSanityRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void Tomorrow_InFuture()
        {
            Assert.Equal("DateSanity.InFuture:Date",
                _context.Message(new CrDates { Date = new DateTime(2026, 12, 6) }, nameof(CrDates.Date)));
        }

        [Fact]
        public void Today_Valid()
        {
            Assert.Equal(string.Empty, _context.Message(new CrDates { Date = new DateTime(2026, 12, 5, 23, 59, 0) }, nameof(CrDates.Date)));
        }

        [Fact]
        public void ExactlyMaxAgeYearsBack_Valid()
        {
            Assert.Equal(string.Empty, _context.Message(new CrDates { Date = new DateTime(2006, 12, 5) }, nameof(CrDates.Date)));
            Assert.Equal(string.Empty, _context.Message(new CrDates { Recent = new DateTime(2025, 12, 5) }, nameof(CrDates.Recent)));
        }

        [Fact]
        public void OneDayOlder_TooOld_NullValid()
        {
            Assert.Equal("DateSanity.TooOld:Date", _context.Message(new CrDates { Date = new DateTime(2006, 12, 4) }, nameof(CrDates.Date)));
            Assert.Equal("DateSanity.TooOld:Recent", _context.Message(new CrDates { Recent = new DateTime(2025, 12, 4) }, nameof(CrDates.Recent)));
            Assert.Equal(string.Empty, _context.Message(new CrDates { Recent = null }, nameof(CrDates.Recent)));
        }

        [Fact]
        public void BusinessDateAcrossMidnight_TakenInTheBusinessZone()
        {
            var vilnius = TestClock.Vilnius();
            vilnius.Current = new DateTime(2026, 12, 5, 23, 30, 0, DateTimeKind.Utc);   // 01:30 on the 6th in Vilnius
            var context = new DomainTestContext(clock: vilnius);
            var utc = new DomainTestContext(clock: new TestClock { Current = vilnius.Current });

            Assert.Equal(string.Empty, context.Message(new CrDates { Date = new DateTime(2026, 12, 6) }, nameof(CrDates.Date)));
            Assert.Equal("DateSanity.InFuture:Date", utc.Message(new CrDates { Date = new DateTime(2026, 12, 6) }, nameof(CrDates.Date)));
        }
    }
}
