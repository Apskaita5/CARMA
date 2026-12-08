using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Linq;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Default implementation of an email validation rule.
    /// </summary>
    public abstract class EmailAddressRuleBase : PropertyValidationRuleBase<IEmailAddressRuleMetadata>,
        IEmailAddressRule
    {
        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, IEmailAddressRuleMetadata ruleMetadata)
        {
            if (propertyMetadata.PropertyType != typeof(string)) throw new ArgumentException(
                $"Cannot handle non string values ({propertyMetadata.Name}: {propertyMetadata.PropertyType.FullName}).",
                nameof(propertyMetadata));

            if (value is string validatedEmail)
            {
                if (validatedEmail.IsNullOrWhiteSpace()) return null;

                if (IsValidEmailAddress(validatedEmail, ruleMetadata.AllowMultipleAddresses)) return null;

                return ValueHelpers.EnsureMessage(this, nameof(GetLocalizedErrorMessageFor),
                    GetLocalizedErrorMessageFor(propertyMetadata.GetDisplayName()));
            }

            return null;
        }

        /// <summary>
        /// Implement this method to get a localized error message for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetLocalizedErrorMessageFor(string localizedPropName);

        /// <summary>
        /// Gets a value indicating whether a value is an email address (or a list of them).
        /// </summary>
        /// <param name="emailAddress">the value to check</param>
        /// <param name="allowMultiple">whether multiple addresses delimited by , or ; are allowed (empty items are
        /// ignored, at least one address is required)</param>
        /// <returns>true if valid</returns>
        protected static bool IsValidEmailAddress(string emailAddress, bool allowMultiple)
        {
            if (allowMultiple)
            {
                var anyValidInList = false;
                foreach (var emailAddressItem in emailAddress.Split(',', ';')
                    .Select(s => s.Trim())
                    .Where(s => s.Length > 0))
                {
                    if (!IsValidEmailAddress(emailAddressItem.Trim()))
                    {
                        return false;
                    }
                    anyValidInList = true;
                }
                return anyValidInList;
            }
            else return IsValidEmailAddress(emailAddress);
        }

        // lenient, but safe to put in a mail header: one @ with something before it, a domain with a dot inside it,
        // no white space (CR/LF included), control characters or list separators
        private static bool IsValidEmailAddress(string emailAddress)
        {
            if (string.IsNullOrEmpty(emailAddress)) return false;

            foreach (var c in emailAddress)
            {
                if (char.IsWhiteSpace(c) || char.IsControl(c) || c == ',' || c == ';') return false;
            }

            var at = emailAddress.IndexOf('@');
            if (at < 1 || at != emailAddress.LastIndexOf('@')) return false;

            var domain = emailAddress.Substring(at + 1);
            var dot = domain.IndexOf('.');
            return dot > 0 && !domain.EndsWith(".", StringComparison.Ordinal)
                && domain.IndexOf("..", StringComparison.Ordinal) < 0;
        }
    }
}
