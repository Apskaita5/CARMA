using System;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// The app's clock: the current time, and the business time zone in which dates are told (what "today" is, when
    /// a business day begins and ends). Use it wherever code needs the current time (never
    /// <see cref="DateTime.Now"/>, <see cref="DateTime.Today"/> or <see cref="DateTime.UtcNow"/>), so that tests can
    /// substitute a fixed one.
    /// </summary>
    /// <remarks>
    /// <para>The application layer supplies the default implementation (the machine's clock, in the configured or
    /// the machine's time zone); domain objects reach it through <see cref="IDomainContext.Clock"/>, rules and
    /// services by constructor injection.</para>
    /// <para>Dates are stored as told in the business time zone (<see cref="DateTimeKind.Unspecified"/>), points in
    /// time as UTC (<see cref="DateTimeKind.Utc"/>). A domain date carries no time zone: a client in another zone
    /// than the business sees the business dates, not its own.</para>
    /// <para>Implementations must be thread safe: the clock is a singleton.</para>
    /// <para>So a process has one business time zone: every "today" (e.g. <c>DateSanity</c>, which is a singleton
    /// rule too) is told in it. A multi-tenant server whose tenants are in different time zones needs a
    /// tenant-aware clock (e.g. one that reads the zone from the current tenant's settings) and scoped rules that
    /// take it; otherwise a date can be in the future for one tenant and valid for another.</para>
    /// </remarks>
    [Service(ServiceLifetime.Singleton)]
    public interface IClock
    {
        /// <summary>
        /// Gets the current time in UTC (<see cref="DateTimeKind.Utc"/>).
        /// </summary>
        DateTime UtcNow { get; }

        /// <summary>
        /// Gets the current time in the business time zone (<see cref="DateTimeKind.Unspecified"/>).
        /// </summary>
        DateTime Now { get; }

        /// <summary>
        /// Gets the current date in the business time zone (<see cref="DateTimeKind.Unspecified"/>, time 00:00).
        /// </summary>
        DateTime Today { get; }

        /// <summary>
        /// Gets the business time zone: the one dates are told in.
        /// </summary>
        TimeZoneInfo BusinessTimeZone { get; }


        /// <summary>
        /// Converts a point in time to the business time zone.
        /// </summary>
        /// <param name="utc">a point in time: UTC; an <see cref="DateTimeKind.Unspecified"/> value is taken as UTC,
        /// a <see cref="DateTimeKind.Local"/> one is converted from the machine's zone</param>
        /// <returns>the time in the business time zone (<see cref="DateTimeKind.Unspecified"/>)</returns>
        DateTime ToBusinessTime(DateTime utc);

        /// <summary>
        /// Converts a time in the business time zone to UTC.
        /// </summary>
        /// <param name="businessTime">a time in the business time zone (the kind is ignored)</param>
        /// <returns>the point in time (<see cref="DateTimeKind.Utc"/>). A time skipped by a daylight saving change is
        /// moved forward by the change (02:30 on a spring-forward night is 03:30); a time that occurs twice is taken
        /// at its first occurrence (daylight time).</returns>
        DateTime ToUtc(DateTime businessTime);

        /// <summary>
        /// Gets the points in time a business day spans: for a query of the records of a date stored in UTC.
        /// </summary>
        /// <param name="businessDate">a date in the business time zone (the time of day and the kind are ignored)
        /// </param>
        /// <returns>the start of the day (inclusive) and the start of the next day (exclusive), UTC; 23 or 25 hours
        /// apart on a daylight saving change</returns>
        (DateTime FromUtc, DateTime ToUtc) GetUtcRange(DateTime businessDate);
    }
}
