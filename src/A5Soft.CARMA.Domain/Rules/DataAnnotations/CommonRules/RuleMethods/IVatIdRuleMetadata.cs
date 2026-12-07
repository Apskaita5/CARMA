namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Metadata for <see cref="IVatIdRule"/>.
    /// </summary>
    public interface IVatIdRuleMetadata : IRuleMetadata
    {
        /// <summary>
        /// Gets a name of the string property holding the country of the id; null or empty for none.
        /// </summary>
        string CountryProperty { get; }
    }
}
