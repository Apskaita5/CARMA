using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Linq;
using System.Text;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Default implementation of an IBAN (international bank account number) validation rule.
    /// </summary>
    public abstract class IbanRuleBase : PropertyValidationRuleBase<IIbanRuleMetadata>,
        IIbanRule
    {
        private const int MinLength = 15;
        private const int MaxLength = 34;


        /// <inheritdoc />
        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, IIbanRuleMetadata ruleMetadata)
        {
            if (propertyMetadata.PropertyType != typeof(string)) throw new ArgumentException(
                $"Cannot handle non string values ({propertyMetadata.Name}: {propertyMetadata.PropertyType.FullName}).",
                nameof(propertyMetadata));

            if (!(value is string text) || text.IsNullOrWhiteSpace()) return null;

            var iban = Normalize(text);
            if (!IsValid(iban)) return ValueHelpers.EnsureMessage(this, nameof(GetLocalizedErrorMessageFor),
                GetLocalizedErrorMessageFor(propertyMetadata.GetDisplayName()));

            var allowed = ruleMetadata.AllowedCountries?.Where(c => !c.IsNullOrWhiteSpace()).ToArray();
            if (null != allowed && allowed.Length > 0)
            {
                var country = iban.Substring(0, 2);
                if (!allowed.Any(c => string.Equals(c.Trim(), country, StringComparison.OrdinalIgnoreCase)))
                    return ValueHelpers.EnsureMessage(this, nameof(GetCountryNotAllowedLocalizedErrorMessageFor),
                        GetCountryNotAllowedLocalizedErrorMessageFor(propertyMetadata.GetDisplayName(), country));
            }

            return null;
        }

        /// <summary>
        /// Implement this method to get a localized error message for an invalid IBAN for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetLocalizedErrorMessageFor(string localizedPropName);

        /// <summary>
        /// Implement this method to get a localized error message for a valid IBAN of a country that is not allowed
        /// for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <param name="countryCode">the country code of the IBAN (upper case)</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetCountryNotAllowedLocalizedErrorMessageFor(string localizedPropName,
            string countryCode);


        /// <summary>
        /// Gets the plain form of an IBAN as typed: without white space, in upper case.
        /// </summary>
        /// <param name="iban">an IBAN as typed</param>
        /// <returns>the plain form; null for null</returns>
        public static string Normalize(string iban)
        {
            if (null == iban) return null;

            var result = new StringBuilder(iban.Length);
            foreach (var c in iban)
            {
                if (!char.IsWhiteSpace(c)) result.Append(char.ToUpperInvariant(c));
            }
            return result.ToString();
        }

        /// <summary>
        /// Gets a value indicating whether a value is a valid IBAN by the generic rules (any country).
        /// </summary>
        /// <param name="iban">an IBAN, as typed or plain</param>
        /// <returns>true if valid; false for null or blank</returns>
        public static bool IsValidIban(string iban) => !iban.IsNullOrWhiteSpace() && IsValid(Normalize(iban));


        private static bool IsValid(string iban)
        {
            if (iban.Length < MinLength || iban.Length > MaxLength) return false;
            if (!IsAsciiLetter(iban[0]) || !IsAsciiLetter(iban[1])) return false;
            if (!IsAsciiDigit(iban[2]) || !IsAsciiDigit(iban[3])) return false;
            if (iban.Any(c => !IsAsciiLetter(c) && !IsAsciiDigit(c))) return false;

            // the first four characters moved to the end, letters as 10..35, the number mod 97 must be 1
            var remainder = 0;
            for (var i = 0; i < iban.Length; i++)
            {
                var c = iban[(i + 4) % iban.Length];
                if (IsAsciiDigit(c)) remainder = (remainder * 10 + (c - '0')) % 97;
                else remainder = (remainder * 100 + (c - 'A' + 10)) % 97;
            }

            return remainder == 1;
        }

        private static bool IsAsciiLetter(char c) => c >= 'A' && c <= 'Z';

        private static bool IsAsciiDigit(char c) => c >= '0' && c <= '9';
    }
}
