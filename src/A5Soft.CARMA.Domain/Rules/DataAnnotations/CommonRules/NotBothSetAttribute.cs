using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds a rule that this property and another one are not both set: either one, or neither.
    /// </summary>
    /// <remarks>
    /// <para>"Set" as for <see cref="RequiredAttribute"/>: not null, not a blank string, not a number that rounds to
    /// zero (a negative one is set), not a default DateTime; for a key reference (<see cref="IsKeyReference"/>) a
    /// valid key (so an empty Guid is set unless it is a key reference).
    /// To require exactly one of the two, add <see cref="AtLeastOneRequiredAttribute"/> too.</para>
    /// <para>Reported on this property; re-checked when the other one changes.</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class NotBothSetAttribute : PropertyValidationAttribute, INotBothSetRuleMetadata
    {
        private int _significantDigits = 2;


        /// <summary>
        /// Not both set rule.
        /// </summary>
        /// <param name="referenceProperty">a name of the other property</param>
        /// <param name="severity">a value indicating severity of broken rule</param>
        public NotBothSetAttribute(string referenceProperty, RuleSeverity severity = RuleSeverity.Error)
            : base(typeof(INotBothSetRule), severity)
        {
            if (referenceProperty.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(referenceProperty));
            ReferenceProperty = referenceProperty.Trim();
            NullIsValid = true;
        }


        /// <inheritdoc cref="IRefPropertyRuleMetadata.ReferenceProperty"/>
        public string ReferenceProperty { get; }

        /// <inheritdoc cref="INotBothSetRuleMetadata.IsKeyReference"/>
        public bool IsKeyReference { get; set; }

        /// <inheritdoc cref="INotBothSetRuleMetadata.SignificantDigits"/>
        public int SignificantDigits
        {
            get => _significantDigits;
            set
            {
                if (value < 0 || value > 15) throw new ArgumentOutOfRangeException(nameof(SignificantDigits), value,
                    "Significant digits must be between 0 and 15.");
                _significantDigits = value;
            }
        }
    }
}
