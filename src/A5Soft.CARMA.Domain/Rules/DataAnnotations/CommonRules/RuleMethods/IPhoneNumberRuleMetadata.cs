namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Metadata for <see cref="IPhoneNumberRule"/>.
    /// </summary>
    public interface IPhoneNumberRuleMetadata : IRuleMetadata
    {
        /// <summary>
        /// Gets a value indicating whether multiple phone numbers can be specified (delimited by , or ;).
        /// </summary>
        bool AllowMultiple { get; }
    }
}
