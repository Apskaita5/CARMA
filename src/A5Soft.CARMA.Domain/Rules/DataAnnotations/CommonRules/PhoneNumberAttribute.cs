using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds a (lenient) phone number validation rule.
    /// </summary>
    /// <remarks>
    /// <para>Only for string properties. A number may start with a +, and holds 7 to 15 digits (the E.164 maximum),
    /// optionally grouped by spaces, dashes, dots and parentheses: "+370 (5) 212-3456". Not checked against any
    /// country's numbering plan. A blank value is valid: add <see cref="RequiredAttribute"/> to require one.</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class PhoneNumberAttribute : PropertyValidationAttribute, IPhoneNumberRuleMetadata
    {
        /// <summary>
        /// Phone number validation rule.
        /// </summary>
        /// <param name="severity">a value indicating severity of broken rule</param>
        public PhoneNumberAttribute(RuleSeverity severity = RuleSeverity.Error)
            : base(typeof(IPhoneNumberRule), severity)
        {
            NullIsValid = true;
        }


        /// <inheritdoc cref="IPhoneNumberRuleMetadata.AllowMultiple"/>
        public bool AllowMultiple { get; set; } = false;
    }
}
