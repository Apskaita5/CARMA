namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Metadata for <see cref="IItemCountRule"/>.
    /// </summary>
    public interface IItemCountRuleMetadata : IRuleMetadata
    {
        /// <summary>
        /// Gets the least number of items the list must hold (0 for no lower limit).
        /// </summary>
        int MinCount { get; }

        /// <summary>
        /// Gets the most items the list may hold (<see cref="int.MaxValue"/> for no upper limit).
        /// </summary>
        int MaxCount { get; }
    }
}
