using System;
using A5Soft.CARMA.Domain.IoC;
using A5Soft.CARMA.Domain.Tests.Fixtures.Helpers;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Helpers
{
    public class EventsTests
    {
        [Fact]
        public void ClockConstructor_StampsTheClocksUtcTime_NewId()
        {
            var clock = new TestClock { Current = new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc) };

            var first = new TestAppEvent(clock);
            var second = new TestAppEvent(clock);

            Assert.Equal(clock.UtcNow, first.OccurredOn);
            Assert.Equal(DateTimeKind.Utc, first.OccurredOn.Kind);
            Assert.NotEqual(first.EventId, second.EventId);
        }

        [Fact]
        public void NullClock_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new TestAppEvent(null));
        }

        [Fact]
        public void SerializationConstructor_KeepsIdAndTime_LocalConvertedToUtc()
        {
            var id = Guid.NewGuid();
            var local = new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Local);
            var unspecified = new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Unspecified);

            var fromLocal = new TestAppEvent(id, local);
            var fromUnspecified = new TestAppEvent(id, unspecified);

            Assert.Equal(id, fromLocal.EventId);
            Assert.Equal(local.ToUniversalTime(), fromLocal.OccurredOn);
            Assert.Equal(DateTimeKind.Utc, fromLocal.OccurredOn.Kind);
            Assert.Equal(new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc), fromUnspecified.OccurredOn);
        }
    }
}
