using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds an email validation rule.
    /// </summary>
    /// <remarks>Lenient, but safe to put in a mail header: one @ with something before it, a domain with a dot inside
    /// it, no white space (CR/LF included), control characters, commas or semicolons (except as the separators of
    /// multiple addresses).</remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class EmailAddressAttribute : PropertyValidationAttribute, IEmailAddressRuleMetadata
    {
        /// <summary>
        /// Email validation rule
        /// </summary>
        public EmailAddressAttribute(RuleSeverity severity = RuleSeverity.Error)
            : base(typeof(IEmailAddressRule), severity)
        {}


        /// <inheritdoc cref="IEmailAddressRuleMetadata.AllowMultipleAddresses"/>
        public bool AllowMultipleAddresses { get; set; } = false;
    }
}
