using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Linq;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Default implementation of a (lenient) phone number validation rule.
    /// </summary>
    public abstract class PhoneNumberRuleBase : PropertyValidationRuleBase<IPhoneNumberRuleMetadata>,
        IPhoneNumberRule
    {
        private const int MinDigits = 7;
        private const int MaxDigits = 15;
        private static readonly char[] Separators = { ',', ';' };


        /// <inheritdoc />
        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, IPhoneNumberRuleMetadata ruleMetadata)
        {
            if (propertyMetadata.PropertyType != typeof(string)) throw new ArgumentException(
                $"Cannot handle non string values ({propertyMetadata.Name}: {propertyMetadata.PropertyType.FullName}).",
                nameof(propertyMetadata));

            if (!(value is string text) || text.IsNullOrWhiteSpace()) return null;

            if (IsValidPhoneNumber(text, ruleMetadata.AllowMultiple)) return null;

            return ValueHelpers.EnsureMessage(this, nameof(GetLocalizedErrorMessageFor),
                GetLocalizedErrorMessageFor(propertyMetadata.GetDisplayName()));
        }

        /// <summary>
        /// Implement this method to get a localized error message for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetLocalizedErrorMessageFor(string localizedPropName);


        /// <summary>
        /// Gets a value indicating whether a value is a phone number (or a list of them) by the lenient rules.
        /// </summary>
        /// <param name="value">the value to check</param>
        /// <param name="allowMultiple">whether multiple numbers delimited by , or ; are allowed (empty items are
        /// ignored, at least one number is required)</param>
        /// <returns>true if valid; false for null or blank</returns>
        public static bool IsValidPhoneNumber(string value, bool allowMultiple)
        {
            if (value.IsNullOrWhiteSpace()) return false;
            if (!allowMultiple) return IsValidSingle(value.Trim());

            var items = value.Split(Separators).Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
            return items.Count > 0 && items.All(IsValidSingle);
        }


        private static bool IsValidSingle(string number)
        {
            var digits = 0;
            var depth = 0;

            for (var i = 0; i < number.Length; i++)
            {
                var c = number[i];
                if (c >= '0' && c <= '9') digits++;
                else if (c == '+')
                {
                    if (i != 0) return false;
                }
                else if (c == '(') { if (++depth > 1) return false; }
                else if (c == ')') { if (--depth < 0) return false; }
                else if (c != ' ' && c != '-' && c != '.') return false;
            }

            return depth == 0 && digits >= MinDigits && digits <= MaxDigits;
        }
    }
}
