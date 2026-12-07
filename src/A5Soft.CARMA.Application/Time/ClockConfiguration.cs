using A5Soft.CARMA.Domain;
using System;

namespace A5Soft.CARMA.Application.Time
{
    /// <summary>
    /// The business time zone of the app's clock, read from the <c>ClockConfiguration</c> section of the app
    /// configuration. Optional: without the section (or with neither id set) the clock uses the machine's time zone.
    /// </summary>
    /// <remarks>
    /// <code>
    /// "ClockConfiguration": {
    ///   "TimeZoneId": "Europe/Vilnius",
    ///   "WindowsTimeZoneId": "FLE Standard Time"
    /// }
    /// </code>
    /// <para>The machine knows either kind of id or both, depending on its system and runtime: the first id the
    /// machine knows is used. An id set but unknown to the machine is no startup failure: the clock then uses the
    /// machine's time zone and logs a warning (<see cref="DefaultClock"/>).</para>
    /// </remarks>
    public class ClockConfiguration : ConfigurationBase, IClockConfiguration
    {
        /// <inheritdoc />
        public override Type InterfaceType => typeof(IClockConfiguration);

        /// <inheritdoc />
        public string TimeZoneId { get; set; }

        /// <inheritdoc />
        public string WindowsTimeZoneId { get; set; }
    }
}
