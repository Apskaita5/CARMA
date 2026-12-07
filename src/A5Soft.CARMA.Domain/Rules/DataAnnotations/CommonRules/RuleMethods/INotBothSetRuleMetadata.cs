namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Metadata for <see cref="INotBothSetRule"/>.
    /// </summary>
    public interface INotBothSetRuleMetadata : IRefPropertyRuleMetadata
    {
        /// <summary>
        /// Gets a value indicating whether the values are references (primary keys) of domain entities: a value is
        /// then set as by <see cref="RequiredAttribute.IsKeyReference"/>.
        /// </summary>
        bool IsKeyReference { get; }

        /// <summary>
        /// Gets significant digits when evaluating numeric values: a value that rounds to zero is not set.
        /// Default is 2.
        /// </summary>
        int SignificantDigits { get; }
    }
}
