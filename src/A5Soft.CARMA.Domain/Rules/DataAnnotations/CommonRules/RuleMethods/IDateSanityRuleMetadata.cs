namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Metadata for <see cref="IDateSanityRule"/>.
    /// </summary>
    public interface IDateSanityRuleMetadata : IRuleMetadata
    {
        /// <summary>
        /// Gets how many years back a date may be: an earlier date is too old. Default is 20.
        /// </summary>
        int MaxAgeYears { get; }
    }
}
