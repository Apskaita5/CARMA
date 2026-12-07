using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds an item count rule to a child list property: the list must hold from
    /// <see cref="MinCount"/> to <see cref="MaxCount"/> items.
    /// </summary>
    /// <remarks>
    /// <para>Only for a child list property (a <see cref="DomainBindingList{TChild}"/>). Counts the live items: an
    /// item removed (kept in the list's deleted items until saved) does not count; a null list counts as empty.</para>
    /// <para>Re-checked whenever an item is added to or removed from the list.</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class ItemCountAttribute : PropertyValidationAttribute, IItemCountRuleMetadata
    {
        /// <summary>
        /// Item count rule.
        /// </summary>
        /// <param name="minCount">the least number of items the list must hold (0 for no lower limit)</param>
        /// <param name="maxCount">the most items the list may hold (<see cref="int.MaxValue"/>, the default, for no
        /// upper limit)</param>
        /// <param name="severity">a value indicating severity of broken rule</param>
        /// <exception cref="ArgumentOutOfRangeException">a negative limit; the max less than the min or less than
        /// 1</exception>
        public ItemCountAttribute(int minCount, int maxCount = int.MaxValue, RuleSeverity severity = RuleSeverity.Error)
            : base(typeof(IItemCountRule), severity)
        {
            if (minCount < 0) throw new ArgumentOutOfRangeException(nameof(minCount), minCount,
                "Min item count cannot be negative.");
            if (maxCount < 1 || maxCount < minCount) throw new ArgumentOutOfRangeException(nameof(maxCount), maxCount,
                "Max item count must be positive and not less than the min item count.");

            MinCount = minCount;
            MaxCount = maxCount;
            NullIsValid = false;
        }


        /// <inheritdoc cref="IItemCountRuleMetadata.MinCount"/>
        public int MinCount { get; }

        /// <inheritdoc cref="IItemCountRuleMetadata.MaxCount"/>
        public int MaxCount { get; }
    }
}
