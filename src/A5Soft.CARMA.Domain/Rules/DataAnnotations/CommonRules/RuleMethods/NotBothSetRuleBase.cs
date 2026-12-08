using A5Soft.CARMA.Domain.Metadata;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Default implementation of a not both set (this and another property) rule.
    /// </summary>
    public abstract class NotBothSetRuleBase : PropertyValidationRuleBase<INotBothSetRuleMetadata>,
        INotBothSetRule
    {
        /// <inheritdoc />
        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, INotBothSetRuleMetadata ruleMetadata)
        {
            var refProp = ruleMetadata.GetReferenceProperty(entityMetadata);

            if (!IsSet(value, ruleMetadata) || !IsSet(refProp.GetValue(instance), ruleMetadata)) return null;

            return ValueHelpers.EnsureMessage(this, nameof(GetLocalizedErrorMessageFor),
                GetLocalizedErrorMessageFor(propertyMetadata.GetDisplayName(), refProp.GetDisplayName()));
        }

        /// <summary>
        /// Implement this method to get a localized error message for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <param name="localizedOtherPropName">a localized name of the other property</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetLocalizedErrorMessageFor(string localizedPropName, string localizedOtherPropName);

        // as the required rule, except that a negative number is set too
        private static bool IsSet(object value, INotBothSetRuleMetadata ruleMetadata)
            => ValueHelpers.IsValidValue(value, ruleMetadata.IsKeyReference, true, ruleMetadata.SignificantDigits,
                false);
    }
}
