using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Metadata for <see cref="ISamePeriodRule"/>.
    /// </summary>
    public interface ISamePeriodRuleMetadata : IRefPropertyRuleMetadata
    {
        /// <summary>
        /// Gets the period both dates must fall in.
        /// </summary>
        DatePeriod Period { get; }

        /// <summary>
        /// Gets the first month (1-12) of the (fiscal) year, for <see cref="DatePeriod.Quarter"/>,
        /// <see cref="DatePeriod.HalfYear"/> and <see cref="DatePeriod.Year"/>. Default is 1 (January).
        /// </summary>
        int FirstMonthOfYear { get; }

        /// <summary>
        /// Gets the first day of a week, for <see cref="DatePeriod.Week"/>. Default is Monday (ISO 8601).
        /// </summary>
        DayOfWeek FirstDayOfWeek { get; }
    }
}
