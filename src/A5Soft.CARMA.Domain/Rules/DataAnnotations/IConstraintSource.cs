namespace A5Soft.CARMA.Domain.Rules.DataAnnotations
{
    /// <summary>
    /// A rule (metadata attribute) that contributes constraints a GUI can act on before input
    /// (<see cref="IPropertyConstraints"/>). Implemented by the common rules for required values, length, value range
    /// and files; only rules of <see cref="RuleSeverity.Error"/> severity are asked.
    /// </summary>
    public interface IConstraintSource
    {
        /// <summary>
        /// Adds the rule's constraints; several rules on the same property merge (the narrowest limit wins).
        /// </summary>
        /// <param name="builder">the builder of the property constraints</param>
        void ApplyTo(PropertyConstraintsBuilder builder);
    }
}
