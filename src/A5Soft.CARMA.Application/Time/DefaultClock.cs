using A5Soft.CARMA.Domain;
using System;
using System.Security;

namespace A5Soft.CARMA.Application.Time
{
    /// <summary>
    /// The default <see cref="IClock"/>: the machine's clock, in the configured business time zone
    /// (<see cref="IClockConfiguration"/>) or the machine's.
    /// </summary>
    /// <remarks>
    /// <para>The time zone: the first configured id the machine knows (<see cref="IClockConfiguration.TimeZoneId"/>,
    /// then <see cref="IClockConfiguration.WindowsTimeZoneId"/>); with neither id set, the machine's zone; with an id
    /// set but none known to the machine, the machine's zone and a warning logged once, as the app runs on but its
    /// dates may differ from the business's.</para>
    /// <para>A singleton: the zone is resolved once, at the first resolution.</para>
    /// </remarks>
    [DefaultServiceImplementation(typeof(IClock))]
    public class DefaultClock : ClockBase
    {
        /// <summary>
        /// Creates the app's clock.
        /// </summary>
        /// <param name="configuration">the business time zone; null for the machine's</param>
        /// <param name="logger">the logger of the warning about an unknown zone; null for none</param>
        public DefaultClock(IClockConfiguration configuration = null, ILogger logger = null)
            : base(ResolveTimeZone(configuration, logger))
        { }


        /// <inheritdoc />
        protected override DateTime GetUtcNow() => DateTime.UtcNow;


        /// <summary>
        /// Resolves the business time zone as <see cref="DefaultClock"/> does.
        /// </summary>
        /// <param name="configuration">the business time zone; null for the machine's</param>
        /// <param name="logger">the logger of the warning about an unknown zone; null for none</param>
        /// <returns>the first configured zone the machine knows; otherwise the machine's zone</returns>
        public static TimeZoneInfo ResolveTimeZone(IClockConfiguration configuration, ILogger logger)
        {
            var ianaId = configuration?.TimeZoneId?.Trim();
            var windowsId = configuration?.WindowsTimeZoneId?.Trim();
            var configured = !string.IsNullOrEmpty(ianaId) || !string.IsNullOrEmpty(windowsId);

            if (!configured) return TimeZoneInfo.Local;

            if (TryFind(ianaId, out var zone) || TryFind(windowsId, out zone)) return zone;

            logger?.LogWarning($"None of the configured business time zones (TimeZoneId \"{ianaId}\", " +
                $"WindowsTimeZoneId \"{windowsId}\") is known to this machine: the app's clock uses the machine's " +
                $"time zone ({TimeZoneInfo.Local.Id}), so its dates may differ from the business's.");

            return TimeZoneInfo.Local;
        }

        private static bool TryFind(string id, out TimeZoneInfo zone)
        {
            zone = null;
            if (string.IsNullOrEmpty(id)) return false;

            try
            {
                zone = TimeZoneInfo.FindSystemTimeZoneById(id);
                return true;
            }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
            catch (SecurityException) { }

            return false;
        }
    }
}
