namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Metadata for <see cref="IIbanRule"/>.
    /// </summary>
    public interface IIbanRuleMetadata : IRuleMetadata
    {
        /// <summary>
        /// Gets the country codes (ISO 3166-1 alpha-2, any case) an IBAN may be of; null or empty for any country.
        /// </summary>
        string[] AllowedCountries { get; }
    }
}
