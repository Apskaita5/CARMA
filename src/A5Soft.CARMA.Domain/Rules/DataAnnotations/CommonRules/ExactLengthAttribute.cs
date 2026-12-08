using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds an exact (string) length validation rule.
    /// </summary>
    /// <remarks>Measures the value as stored, spaces included; an empty value is not checked (add
    /// <see cref="RequiredAttribute"/> to require one).</remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class ExactLengthAttribute : PropertyValidationAttribute, IStringLengthRuleMetadata, IConstraintSource
    {
        /// <summary>
        ///  exact string length rule
        /// </summary>
        /// <param name="length">string length (that is valid)</param>
        /// <param name="severity">a value indicating severity of broken rule</param>
        public ExactLengthAttribute(int length, RuleSeverity severity = RuleSeverity.Error)
            : base(typeof(IExactLengthRule), severity)
        {
            if (length < 1) throw new ArgumentOutOfRangeException(nameof(length),
                length, "Exact length must be a positive number.");
            LengthLimit = length;
            NullIsValid = true;
        }


        /// <inheritdoc cref="IStringLengthRuleMetadata.LengthLimit"/>
        public int LengthLimit { get; }


        /// <inheritdoc cref="IConstraintSource.ApplyTo"/>
        public void ApplyTo(PropertyConstraintsBuilder builder)
        {
            if (null == builder) throw new ArgumentNullException(nameof(builder));
            builder.SetMinLength(LengthLimit).SetMaxLength(LengthLimit);
        }
    }
}
