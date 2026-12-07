using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds a rule that this date and another date property fall in the same period: the same
    /// day, week, month, or quarter, half or year of a calendar or fiscal year.
    /// </summary>
    /// <remarks>
    /// <para>For <see cref="DateTime"/> and <see cref="DateTimeOffset"/> properties (nullable included), both of the
    /// same type. A <see cref="DateTime"/> is taken as it is (a business date); a <see cref="DateTimeOffset"/> is a
    /// point in time, converted to the business time zone of the app's clock (<see cref="IClock"/>) first.</para>
    /// <para>Not checked while either date is not set. Reported on this property; re-checked when the other one
    /// changes.</para>
    /// <example><code>
    /// // a fiscal year from July to June: both dates in the same fiscal quarter
    /// [SamePeriod(nameof(PeriodStart), DatePeriod.Quarter, FirstMonthOfYear = 7)]
    /// public DateTime PeriodEnd { get => _periodEnd; set => SetPropertyValue(ref _periodEnd, value); }
    /// </code></example>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class SamePeriodAttribute : PropertyValidationAttribute, ISamePeriodRuleMetadata
    {
        private int _firstMonthOfYear = 1;
        private DayOfWeek _firstDayOfWeek = DayOfWeek.Monday;


        /// <summary>
        /// Same period rule.
        /// </summary>
        /// <param name="referenceProperty">a name of the other date property</param>
        /// <param name="period">the period both dates must fall in</param>
        /// <param name="severity">a value indicating severity of broken rule</param>
        public SamePeriodAttribute(string referenceProperty, DatePeriod period,
            RuleSeverity severity = RuleSeverity.Error) : base(typeof(ISamePeriodRule), severity)
        {
            if (referenceProperty.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(referenceProperty));
            if (!Enum.IsDefined(typeof(DatePeriod), period)) throw new ArgumentOutOfRangeException(nameof(period),
                period, "Unknown period.");

            ReferenceProperty = referenceProperty.Trim();
            Period = period;
            NullIsValid = true;
        }


        /// <inheritdoc cref="IRefPropertyRuleMetadata.ReferenceProperty"/>
        public string ReferenceProperty { get; }

        /// <inheritdoc cref="ISamePeriodRuleMetadata.Period"/>
        public DatePeriod Period { get; }

        /// <inheritdoc cref="ISamePeriodRuleMetadata.FirstMonthOfYear"/>
        /// <exception cref="ArgumentOutOfRangeException">not from 1 to 12</exception>
        public int FirstMonthOfYear
        {
            get => _firstMonthOfYear;
            set
            {
                if (value < 1 || value > 12) throw new ArgumentOutOfRangeException(nameof(FirstMonthOfYear), value,
                    "First month of year must be from 1 to 12.");
                _firstMonthOfYear = value;
            }
        }

        /// <inheritdoc cref="ISamePeriodRuleMetadata.FirstDayOfWeek"/>
        /// <exception cref="ArgumentOutOfRangeException">not a day of week</exception>
        public DayOfWeek FirstDayOfWeek
        {
            get => _firstDayOfWeek;
            set
            {
                if (!Enum.IsDefined(typeof(DayOfWeek), value)) throw new ArgumentOutOfRangeException(
                    nameof(FirstDayOfWeek), value, "Unknown day of week.");
                _firstDayOfWeek = value;
            }
        }
    }
}
