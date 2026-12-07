using A5Soft.CARMA.Domain;

namespace A5Soft.CARMA.Application.Time
{
    /// <summary>
    /// The business time zone of the app's clock (<see cref="IClock.BusinessTimeZone"/>): given by two ids, so that
    /// one configuration serves deployments on both Linux (IANA ids) and Windows (Windows ids).
    /// </summary>
    /// <remarks>Optional: with neither id set the clock uses the machine's time zone.</remarks>
    [Service(ServiceLifetime.Singleton)]
    public interface IClockConfiguration
    {
        /// <summary>
        /// Gets the IANA id of the business time zone (e.g. "Europe/Vilnius"); tried first. Null or blank for none.
        /// </summary>
        string TimeZoneId { get; }

        /// <summary>
        /// Gets the Windows id of the business time zone (e.g. "FLE Standard Time"); tried when
        /// <see cref="TimeZoneId"/> is not set or not known to the machine. Null or blank for none.
        /// </summary>
        string WindowsTimeZoneId { get; }
    }
}
