using A5Soft.CARMA.Domain.Metadata;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Default implementation of a same period (as another date property) rule.
    /// </summary>
    public abstract class SamePeriodRuleBase : PropertyValidationRuleBase<ISamePeriodRuleMetadata>,
        ISamePeriodRule
    {
        private readonly IClock _clock;


        /// <summary>
        /// Creates the rule.
        /// </summary>
        /// <param name="clock">the app's clock: the business time zone a <see cref="DateTimeOffset"/> is told in
        /// </param>
        protected SamePeriodRuleBase(IClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }


        /// <inheritdoc />
        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, ISamePeriodRuleMetadata ruleMetadata)
        {
            var refProp = ruleMetadata.GetReferenceProperty(entityMetadata);

            var date = ToBusinessDate(value, propertyMetadata, entityMetadata);
            var refDate = ToBusinessDate(refProp.GetValue(instance), refProp, entityMetadata);
            if (!date.HasValue || !refDate.HasValue) return null;

            if (GetPeriodStart(date.Value, ruleMetadata) == GetPeriodStart(refDate.Value, ruleMetadata)) return null;

            return GetLocalizedErrorMessageFor(propertyMetadata.GetDisplayName(), refProp.GetDisplayName(),
                ruleMetadata.Period);
        }

        /// <summary>
        /// Implement this method to get a localized error message for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <param name="localizedOtherPropName">a localized name of the other property</param>
        /// <param name="period">the period both dates must fall in</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetLocalizedErrorMessageFor(string localizedPropName, string localizedOtherPropName,
            DatePeriod period);

        /// <summary>
        /// Gets the first date of the period a date falls in.
        /// </summary>
        /// <param name="date">a date (the time of day is ignored)</param>
        /// <param name="period">the period</param>
        /// <param name="firstMonthOfYear">the first month (1-12) of the (fiscal) year, for a quarter, a half year
        /// and a year</param>
        /// <param name="firstDayOfWeek">the first day of a week, for a week</param>
        /// <returns>the first date of the period</returns>
        public static DateTime GetPeriodStart(DateTime date, DatePeriod period, int firstMonthOfYear,
            DayOfWeek firstDayOfWeek)
        {
            if (firstMonthOfYear < 1 || firstMonthOfYear > 12) throw new ArgumentOutOfRangeException(
                nameof(firstMonthOfYear), firstMonthOfYear, "First month of year must be from 1 to 12.");

            date = date.Date;
            switch (period)
            {
                case DatePeriod.Day: return date;
                case DatePeriod.Week:
                    return date.AddDays(-(((int)date.DayOfWeek - (int)firstDayOfWeek + 7) % 7));
                case DatePeriod.Month: return new DateTime(date.Year, date.Month, 1, 0, 0, 0, date.Kind);
                case DatePeriod.Quarter: return GetYearPartStart(date, firstMonthOfYear, 3);
                case DatePeriod.HalfYear: return GetYearPartStart(date, firstMonthOfYear, 6);
                case DatePeriod.Year: return GetYearPartStart(date, firstMonthOfYear, 12);
                default: throw new ArgumentOutOfRangeException(nameof(period), period, "Unknown period.");
            }
        }


        private static DateTime GetPeriodStart(DateTime date, ISamePeriodRuleMetadata ruleMetadata)
            => GetPeriodStart(date, ruleMetadata.Period, ruleMetadata.FirstMonthOfYear, ruleMetadata.FirstDayOfWeek);

        private static DateTime GetYearPartStart(DateTime date, int firstMonthOfYear, int months)
        {
            var yearStart = date.Month >= firstMonthOfYear ? date.Year : date.Year - 1;
            var monthsIn = (date.Month - firstMonthOfYear + 12) % 12;
            return new DateTime(yearStart, firstMonthOfYear, 1, 0, 0, 0, date.Kind).AddMonths(monthsIn / months * months);
        }

        private DateTime? ToBusinessDate(object value, IPropertyMetadata property, IEntityMetadata entityMetadata)
        {
            switch (value)
            {
                case null: return null;
                case DateTime date: return DateTime.SpecifyKind(date, DateTimeKind.Unspecified);
                case DateTimeOffset point: return _clock.ToBusinessTime(point.UtcDateTime);
                default:
                    if (value == DBNull.Value) return null;
                    throw new ArgumentException($"Cannot handle non date values ({entityMetadata.EntityType.Name}." +
                        $"{property.Name}: {property.PropertyType.FullName}).", nameof(value));
            }
        }
    }
}
