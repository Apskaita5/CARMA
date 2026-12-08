using A5Soft.CARMA.Domain.Metadata;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// A base for the app's VAT (value added tax) identification number rule: reads the country, the app decides
    /// validity.
    /// </summary>
    public abstract class VatIdRuleBase : PropertyValidationRuleBase<IVatIdRuleMetadata>,
        IVatIdRule
    {
        /// <inheritdoc />
        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, IVatIdRuleMetadata ruleMetadata)
        {
            if (propertyMetadata.PropertyType != typeof(string)) throw new ArgumentException(
                $"Cannot handle non string values ({propertyMetadata.Name}: {propertyMetadata.PropertyType.FullName}).",
                nameof(propertyMetadata));

            if (!(value is string id) || id.IsNullOrWhiteSpace()) return null;

            var country = ruleMetadata.CountryProperty.IsNullOrWhiteSpace() ? string.Empty
                : RuleProperties.GetCountry(instance, entityMetadata, ruleMetadata.CountryProperty.Trim());

            if (IsValidVatId(id.Trim(), country)) return null;

            return ValueHelpers.EnsureMessage(this, nameof(GetLocalizedErrorMessageFor),
                GetLocalizedErrorMessageFor(propertyMetadata.GetDisplayName(), country));
        }

        /// <summary>
        /// Implement this method to check an id.
        /// </summary>
        /// <param name="value">the id (trimmed, not blank)</param>
        /// <param name="countryCode">the country of the id (trimmed); empty when there is no country property or it
        /// is not set</param>
        /// <returns>true if the id is valid</returns>
        /// <remarks>Stateless and thread safe: the rule is a singleton.</remarks>
        protected abstract bool IsValidVatId(string value, string countryCode);

        /// <summary>
        /// Implement this method to get a localized error message for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <param name="countryCode">the country of the id; empty when none</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetLocalizedErrorMessageFor(string localizedPropName, string countryCode);
    }
}
