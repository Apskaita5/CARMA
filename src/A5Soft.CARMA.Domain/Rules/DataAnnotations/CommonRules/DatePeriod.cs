namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// A calendar period, for <see cref="SamePeriodAttribute"/>.
    /// </summary>
    public enum DatePeriod
    {
        /// <summary>The same date.</summary>
        Day = 0,

        /// <summary>The same week, starting on the first day of week of the app's rule implementation
        /// (<see cref="RuleMethods.SamePeriodRuleBase"/>).</summary>
        Week = 1,

        /// <summary>The same calendar month.</summary>
        Month = 2,

        /// <summary>The same quarter of the (fiscal) year starting in the first month of year of the app's rule
        /// implementation (<see cref="RuleMethods.SamePeriodRuleBase"/>).</summary>
        Quarter = 3,

        /// <summary>The same half of the (fiscal) year starting in the first month of year of the app's rule
        /// implementation (<see cref="RuleMethods.SamePeriodRuleBase"/>).</summary>
        HalfYear = 4,

        /// <summary>The same (fiscal) year starting in the first month of year of the app's rule implementation
        /// (<see cref="RuleMethods.SamePeriodRuleBase"/>).</summary>
        Year = 5
    }
}
