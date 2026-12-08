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
    }
}
