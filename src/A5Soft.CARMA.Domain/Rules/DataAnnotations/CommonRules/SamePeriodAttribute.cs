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
    /// <para>Where a year begins (a fiscal year) and on which day a week begins is not the attribute's: the app's
    /// rule implementation tells it (<see cref="SamePeriodRuleBase"/>), e.g. from the tenant's settings.</para>
    /// <para>Not checked while either date is not set. Reported on this property; re-checked when the other one
    /// changes.</para>
    /// <example><code>
    /// // both dates in the same quarter of the (fiscal) year
    /// [SamePeriod(nameof(PeriodStart), DatePeriod.Quarter)]
    /// public DateTime PeriodEnd { get => _periodEnd; set => SetPropertyValue(ref _periodEnd, value); }
    /// </code></example>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class SamePeriodAttribute : PropertyValidationAttribute, ISamePeriodRuleMetadata
    {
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
    }
}
