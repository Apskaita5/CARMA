using System;

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    /// <summary>
    /// The app's clock for tests: the time is what the test sets (UTC), told in the given business time zone (UTC by
    /// default).
    /// </summary>
    public sealed class TestClock : IClock
    {
        public TestClock(TimeZoneInfo businessTimeZone = null)
        {
            BusinessTimeZone = businessTimeZone ?? TimeZoneInfo.Utc;
        }

        public DateTime Current { get; set; } = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);

        public DateTime UtcNow => DateTime.SpecifyKind(Current, DateTimeKind.Utc);

        public DateTime Now => ToBusinessTime(UtcNow);

        public DateTime Today => Now.Date;

        public TimeZoneInfo BusinessTimeZone { get; }

        public DateTime ToBusinessTime(DateTime utc) => DateTime.SpecifyKind(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), BusinessTimeZone),
            DateTimeKind.Unspecified);

        public DateTime ToUtc(DateTime businessTime) => TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(businessTime, DateTimeKind.Unspecified), BusinessTimeZone);

        public (DateTime FromUtc, DateTime ToUtc) GetUtcRange(DateTime businessDate)
            => (ToUtc(businessDate.Date), ToUtc(businessDate.Date.AddDays(1)));
    }
}
