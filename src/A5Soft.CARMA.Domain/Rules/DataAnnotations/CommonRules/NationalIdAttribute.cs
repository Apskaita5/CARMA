using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds a national identification number rule: a personal code of a natural person, or a
    /// registration code of a company, of a country.
    /// </summary>
    /// <remarks>
    /// <para>Only for string properties. The format of an id differs by country and owner kind, so the framework
    /// checks nothing itself: the app's rule implementation (<see cref="NationalIdRuleBase"/>) decides, given the
    /// value, whether the owner is a natural person (<see cref="PersonProperty"/>) and the country
    /// (<see cref="CountryProperty"/>; empty when not set, e.g. for the app's own country). A blank value is valid:
    /// add <see cref="RequiredAttribute"/> to require one.</para>
    /// <para>Re-checked when the person or the country property changes.</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class NationalIdAttribute : PropertyValidationAttribute, INationalIdRuleMetadata
    {
        /// <summary>
        /// National identification number rule.
        /// </summary>
        /// <param name="personProperty">a name of the bool property telling whether the owner is a natural person
        /// (true) or a company (false); see <see cref="PersonPropertyInversed"/></param>
        /// <param name="countryProperty">a name of the string property holding the country of the id</param>
        /// <param name="severity">a value indicating severity of broken rule</param>
        public NationalIdAttribute(string personProperty, string countryProperty,
            RuleSeverity severity = RuleSeverity.Error) : base(typeof(INationalIdRule), severity)
        {
            if (personProperty.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(personProperty));
            if (countryProperty.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(countryProperty));

            PersonProperty = personProperty.Trim();
            CountryProperty = countryProperty.Trim();
            NullIsValid = true;
        }


        /// <inheritdoc cref="INationalIdRuleMetadata.PersonProperty"/>
        public string PersonProperty { get; }

        /// <inheritdoc cref="INationalIdRuleMetadata.PersonPropertyInversed"/>
        public bool PersonPropertyInversed { get; set; }

        /// <inheritdoc cref="INationalIdRuleMetadata.CountryProperty"/>
        public string CountryProperty { get; }


        /// <inheritdoc />
        protected override void AddRelatedProperties(HashSet<string> relatedProperties)
        {
            base.AddRelatedProperties(relatedProperties);
            relatedProperties.Add(PersonProperty);
            relatedProperties.Add(CountryProperty);
        }
    }
}
