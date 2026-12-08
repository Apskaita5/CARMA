using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;
using System.Collections.Generic;
using System.Text;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds a VAT (value added tax) identification number rule.
    /// </summary>
    /// <remarks>
    /// <para>Only for string properties. The format of an id differs by country, so the framework checks nothing
    /// itself: the app's rule implementation (<see cref="VatIdRuleBase"/>) decides, given the value and the country
    /// (<see cref="CountryProperty"/>, optional; empty when none or not set, e.g. to read the country from an EU
    /// prefix such as "LT"). A blank value is valid: add <see cref="RequiredAttribute"/> to require one.</para>
    /// <para>Re-checked when the country property changes.</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class VatIdAttribute : PropertyValidationAttribute, IVatIdRuleMetadata
    {
        /// <summary>
        /// VAT identification number rule.
        /// </summary>
        /// <param name="severity">a value indicating severity of broken rule</param>
        public VatIdAttribute(RuleSeverity severity = RuleSeverity.Error)
            : base(typeof(IVatIdRule), severity)
        {
            NullIsValid = true;
        }


        /// <inheritdoc cref="IVatIdRuleMetadata.CountryProperty"/>
        public string CountryProperty { get; set; }


        /// <inheritdoc />
        protected override void AddRelatedProperties(HashSet<string> relatedProperties)
        {
            base.AddRelatedProperties(relatedProperties);
            if (!CountryProperty.IsNullOrWhiteSpace()) relatedProperties.Add(CountryProperty.Trim());
        }
    }
}
