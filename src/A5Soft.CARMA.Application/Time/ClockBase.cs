using A5Soft.CARMA.Domain;
using System;

namespace A5Soft.CARMA.Application.Time
{
    /// <summary>
    /// A base for clocks: the time zone conversions of <see cref="IClock"/> over a source of the current UTC time.
    /// Derive a test clock from it to fix or move the time.
    /// </summary>
    /// <remarks>Thread safe, as long as <see cref="GetUtcNow"/> is.</remarks>
    public abstract class ClockBase : IClock
    {
        private static readonly TimeSpan GapStep = TimeSpan.FromMinutes(15);
        private const int MaxGapSteps = 4 * 24;


        /// <summary>
        /// Creates a clock.
        /// </summary>
        /// <param name="businessTimeZone">the business time zone</param>
        protected ClockBase(TimeZoneInfo businessTimeZone)
        {
            BusinessTimeZone = businessTimeZone ?? throw new ArgumentNullException(nameof(businessTimeZone));
        }


        /// <inheritdoc />
        public DateTime UtcNow => AsUtc(GetUtcNow());

        /// <inheritdoc />
        public DateTime Now => ToBusinessTime(UtcNow);

        /// <inheritdoc />
        public DateTime Today => Now.Date;

        /// <inheritdoc />
        public TimeZoneInfo BusinessTimeZone { get; }


        /// <summary>
        /// Gets the current time in UTC.
        /// </summary>
        /// <returns>the current time; a <see cref="DateTimeKind.Unspecified"/> value is taken as UTC, a
        /// <see cref="DateTimeKind.Local"/> one is converted from the machine's zone</returns>
        protected abstract DateTime GetUtcNow();


        /// <inheritdoc />
        public DateTime ToBusinessTime(DateTime utc)
            => DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(AsUtc(utc), BusinessTimeZone),
                DateTimeKind.Unspecified);

        /// <inheritdoc />
        public DateTime ToUtc(DateTime businessTime)
        {
            var local = DateTime.SpecifyKind(businessTime, DateTimeKind.Unspecified);
            var zone = BusinessTimeZone;

            // skipped by a spring-forward: at the offset before the gap, which reads as moved forward by the change
            if (zone.IsInvalidTime(local))
                return DateTime.SpecifyKind(local - GetOffsetBeforeGap(local), DateTimeKind.Utc);

            // occurs twice: the first occurrence has the offset before the fall-back, the larger one
            if (zone.IsAmbiguousTime(local))
            {
                var offsets = zone.GetAmbiguousTimeOffsets(local);
                var offset = offsets[0];
                foreach (var candidate in offsets) if (candidate > offset) offset = candidate;
                return DateTime.SpecifyKind(local - offset, DateTimeKind.Utc);
            }

            return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeToUtc(local, zone), DateTimeKind.Utc);
        }

        /// <inheritdoc />
        public (DateTime FromUtc, DateTime ToUtc) GetUtcRange(DateTime businessDate)
        {
            var date = DateTime.SpecifyKind(businessDate.Date, DateTimeKind.Unspecified);
            return (ToUtc(date), ToUtc(date.AddDays(1)));
        }


        private TimeSpan GetOffsetBeforeGap(DateTime local)
        {
            var probe = local;
            for (var i = 0; i < MaxGapSteps; i++)
            {
                probe = probe.Subtract(GapStep);
                if (!BusinessTimeZone.IsInvalidTime(probe)) return BusinessTimeZone.GetUtcOffset(probe);
            }

            return BusinessTimeZone.BaseUtcOffset;
        }

        private static DateTime AsUtc(DateTime value)
        {
            switch (value.Kind)
            {
                case DateTimeKind.Utc: return value;
                case DateTimeKind.Local: return value.ToUniversalTime();
                default: return DateTime.SpecifyKind(value, DateTimeKind.Utc);
            }
        }
    }
}
