using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds a min string length validation rule.
    /// </summary>
    /// <remarks>Measures the text without leading and trailing spaces (spaces are no content); a blank value is not
    /// checked (add <see cref="RequiredAttribute"/> to require one).</remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class MinLengthAttribute : PropertyValidationAttribute, IStringLengthRuleMetadata, IConstraintSource
    {
        /// <summary>
        ///  min string length rule
        /// </summary>
        /// <param name="minLength">min string length</param>
        /// <param name="severity">a value indicating severity of broken rule</param>
        public MinLengthAttribute(int minLength, RuleSeverity severity = RuleSeverity.Error)
            : base(typeof(IMinLengthRule), severity)
        {
            if (minLength < 1) throw new ArgumentOutOfRangeException(nameof(minLength),
                minLength, "Minimum length must be a positive number (use no rule for 0).");
            LengthLimit = minLength;
            NullIsValid = true;
        }


        /// <inheritdoc cref="IStringLengthRuleMetadata.LengthLimit"/>
        public int LengthLimit { get; }


        /// <inheritdoc cref="IConstraintSource.ApplyTo"/>
        public void ApplyTo(PropertyConstraintsBuilder builder)
        {
            if (null == builder) throw new ArgumentNullException(nameof(builder));
            builder.SetMinLength(LengthLimit);
        }
    }
}
