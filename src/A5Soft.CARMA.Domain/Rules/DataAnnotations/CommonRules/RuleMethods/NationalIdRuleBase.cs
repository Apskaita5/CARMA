using A5Soft.CARMA.Domain.Metadata;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// A base for the app's national identification number rule: reads the owner kind and the country, the app
    /// decides validity.
    /// </summary>
    public abstract class NationalIdRuleBase : PropertyValidationRuleBase<INationalIdRuleMetadata>,
        INationalIdRule
    {
        /// <inheritdoc />
        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, INationalIdRuleMetadata ruleMetadata)
        {
            if (propertyMetadata.PropertyType != typeof(string)) throw new ArgumentException(
                $"Cannot handle non string values ({propertyMetadata.Name}: {propertyMetadata.PropertyType.FullName}).",
                nameof(propertyMetadata));

            if (!(value is string id) || id.IsNullOrWhiteSpace()) return null;

            var personProp = RuleProperties.Get(entityMetadata, ruleMetadata.PersonProperty);
            var personValue = personProp.GetValue(instance);
            if (!(personValue is bool flag)) return null;   // a nullable flag not set yet: the owner kind is unknown
            var isNaturalPerson = flag != ruleMetadata.PersonPropertyInversed;

            var country = RuleProperties.GetCountry(instance, entityMetadata, ruleMetadata.CountryProperty);

            if (IsValidNationalId(id.Trim(), isNaturalPerson, country)) return null;

            return ValueHelpers.EnsureMessage(this, nameof(GetLocalizedErrorMessageFor),
                GetLocalizedErrorMessageFor(propertyMetadata.GetDisplayName(), isNaturalPerson, country));
        }

        /// <summary>
        /// Implement this method to check an id.
        /// </summary>
        /// <param name="value">the id (trimmed, not blank)</param>
        /// <param name="isNaturalPerson">whether the owner is a natural person (otherwise a company)</param>
        /// <param name="countryCode">the country of the id (trimmed); empty when not set, e.g. to take the app's
        /// own country</param>
        /// <returns>true if the id is valid</returns>
        /// <remarks>Stateless and thread safe: the rule is a singleton.</remarks>
        protected abstract bool IsValidNationalId(string value, bool isNaturalPerson, string countryCode);

        /// <summary>
        /// Implement this method to get a localized error message for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <param name="isNaturalPerson">whether the owner is a natural person (otherwise a company)</param>
        /// <param name="countryCode">the country of the id; empty when not set</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetLocalizedErrorMessageFor(string localizedPropName, bool isNaturalPerson,
            string countryCode);
    }
}
