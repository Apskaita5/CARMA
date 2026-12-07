namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// A calendar period, for <see cref="SamePeriodAttribute"/>.
    /// </summary>
    public enum DatePeriod
    {
        /// <summary>The same date.</summary>
        Day = 0,

        /// <summary>The same week, starting on <see cref="SamePeriodAttribute.FirstDayOfWeek"/> (Monday by default,
        /// as ISO 8601).</summary>
        Week = 1,

        /// <summary>The same calendar month.</summary>
        Month = 2,

        /// <summary>The same quarter of the (fiscal) year starting in
        /// <see cref="SamePeriodAttribute.FirstMonthOfYear"/>.</summary>
        Quarter = 3,

        /// <summary>The same half of the (fiscal) year starting in
        /// <see cref="SamePeriodAttribute.FirstMonthOfYear"/>.</summary>
        HalfYear = 4,

        /// <summary>The same (fiscal) year starting in <see cref="SamePeriodAttribute.FirstMonthOfYear"/>.</summary>
        Year = 5
    }
}
