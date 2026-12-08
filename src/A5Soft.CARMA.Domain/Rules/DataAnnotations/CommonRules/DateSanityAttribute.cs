using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds date sanity rule, i.e. not in future and not too far in past (more than
    /// <see cref="MaxAgeYears"/> years, 20 by default). "Today" is the business date of the app's clock
    /// (<see cref="IClock.Today"/>).
    /// </summary>
    /// <remarks>Only for <see cref="DateTime"/> properties (nullable included).</remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class DateSanityAttribute : PropertyValidationAttribute, IDateSanityRuleMetadata
    {
        private int _maxAgeYears = 20;


        /// <summary>
        /// Date sanity rule, i.e. not in future and not too far in past (more than <see cref="MaxAgeYears"/> years).
        /// </summary>
        /// <param name="severity">Rule severity, default - <see cref="RuleSeverity.Warning"/>.</param>
        public DateSanityAttribute(RuleSeverity severity = RuleSeverity.Warning)
            : base(typeof(IDateSanityRule), severity)
        {
            NullIsValid = true;
        }

        /// <inheritdoc cref="IDateSanityRuleMetadata.MaxAgeYears"/>
        /// <exception cref="ArgumentOutOfRangeException">less than 1 or more than 200</exception>
        public int MaxAgeYears
        {
            get => _maxAgeYears;
            set
            {
                if (value < 1 || value > 200) throw new ArgumentOutOfRangeException(nameof(MaxAgeYears), value,
                    "Max age must be from 1 to 200 years.");
                _maxAgeYears = value;
            }
        }
    }
}
