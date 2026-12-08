using A5Soft.CARMA.Domain.Metadata;
using System.Collections;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Default implementation of an item count (of a child list) rule.
    /// </summary>
    public abstract class ItemCountRuleBase : PropertyValidationRuleBase<IItemCountRuleMetadata>,
        IItemCountRule
    {
        /// <inheritdoc />
        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, IItemCountRuleMetadata ruleMetadata)
        {
            var count = CountItems(value);

            if (count < ruleMetadata.MinCount)
                return ValueHelpers.EnsureMessage(this, nameof(GetTooFewLocalizedErrorMessageFor),
                    GetTooFewLocalizedErrorMessageFor(propertyMetadata.GetDisplayName(), ruleMetadata.MinCount));
            if (count > ruleMetadata.MaxCount)
                return ValueHelpers.EnsureMessage(this, nameof(GetTooManyLocalizedErrorMessageFor),
                    GetTooManyLocalizedErrorMessageFor(propertyMetadata.GetDisplayName(), ruleMetadata.MaxCount));

            return null;
        }

        /// <summary>
        /// Implement this method to get a localized error message for too few items for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <param name="minCount">the least number of items the list must hold</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetTooFewLocalizedErrorMessageFor(string localizedPropName, int minCount);

        /// <summary>
        /// Implement this method to get a localized error message for too many items for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <param name="maxCount">the most items the list may hold</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetTooManyLocalizedErrorMessageFor(string localizedPropName, int maxCount);

        // a domain list holds its live items only: the removed ones wait in its deleted items
        private static int CountItems(object value)
        {
            switch (value)
            {
                case null: return 0;
                case ICollection collection: return collection.Count;
                case IEnumerable enumerable:
                    var count = 0;
                    foreach (var _ in enumerable) count++;
                    return count;
                default: return 0;
            }
        }
    }
}
