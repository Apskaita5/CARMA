namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Metadata for <see cref="INationalIdRule"/>.
    /// </summary>
    public interface INationalIdRuleMetadata : IRuleMetadata
    {
        /// <summary>
        /// Gets a name of the bool property telling whether the owner of the id is a natural person (true) or a
        /// company (false); reversed by <see cref="PersonPropertyInversed"/>.
        /// </summary>
        string PersonProperty { get; }

        /// <summary>
        /// Gets a value indicating whether <see cref="PersonProperty"/> tells a company when true (e.g. an
        /// <c>IsCompany</c> property).
        /// </summary>
        bool PersonPropertyInversed { get; }

        /// <summary>
        /// Gets a name of the string property holding the country of the id.
        /// </summary>
        string CountryProperty { get; }
    }
}
