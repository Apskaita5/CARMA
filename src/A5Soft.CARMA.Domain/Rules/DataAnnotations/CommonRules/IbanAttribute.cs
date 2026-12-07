using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds an IBAN (international bank account number) validation rule.
    /// </summary>
    /// <remarks>
    /// <para>Only for string properties. Spaces and letter case are ignored (an IBAN is often typed in groups of
    /// four); the property keeps what the user typed, normalize it with <see cref="IbanRuleBase.Normalize"/> where
    /// the app needs the plain form.</para>
    /// <para>Generic check, the same for every country: a country code, two check digits and up to 30 letters and
    /// digits, 15 to 34 characters in all, valid by the ISO 13616 checksum (mod 97). The length of a particular
    /// country is not checked. A blank value is valid: add <see cref="RequiredAttribute"/> to require one.</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class IbanAttribute : PropertyValidationAttribute, IIbanRuleMetadata
    {
        /// <summary>
        /// IBAN validation rule.
        /// </summary>
        /// <param name="severity">a value indicating severity of broken rule</param>
        public IbanAttribute(RuleSeverity severity = RuleSeverity.Error)
            : base(typeof(IIbanRule), severity)
        {
            NullIsValid = true;
        }


        /// <inheritdoc cref="IIbanRuleMetadata.AllowedCountries"/>
        public string[] AllowedCountries { get; set; }
    }
}
