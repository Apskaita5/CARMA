using A5Soft.CARMA.Domain.Metadata;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Default implementation of a date sanity check rule: "today" is the business date of the app's clock.
    /// </summary>
    public abstract class DateSanityRuleBase : PropertyValidationRuleBase<IDateSanityRuleMetadata>,
        IDateSanityRule
    {
        private readonly IClock _clock;


        /// <summary>
        /// Creates the rule.
        /// </summary>
        /// <param name="clock">the app's clock: tells today's business date</param>
        protected DateSanityRuleBase(IClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }


        /// <inheritdoc />
        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, IDateSanityRuleMetadata ruleMetadata)
        {
            if (propertyMetadata.PropertyType != typeof(DateTime) &&
                propertyMetadata.PropertyType != typeof(DateTime?)) throw new ArgumentException(
                    $"Cannot handle non DateTime values ({propertyMetadata.Name}: {propertyMetadata.PropertyType.FullName}).",
                    nameof(propertyMetadata));

            if (value is DateTime validatedDate)
            {
                var today = _clock.Today.Date;
                if (validatedDate.Date > today)
                    return ValueHelpers.EnsureMessage(this, nameof(GetInFutureLocalizedErrorMessageFor),
                        GetInFutureLocalizedErrorMessageFor(propertyMetadata.GetDisplayName()));
                if (validatedDate.Date < today.AddYears(-ruleMetadata.MaxAgeYears))
                    return ValueHelpers.EnsureMessage(this, nameof(GetTooOldLocalizedErrorMessageFor),
                        GetTooOldLocalizedErrorMessageFor(propertyMetadata.GetDisplayName()));
            }

            return null;
        }

        /// <summary>
        /// Implement this method to get a localized error message if the value is too old for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetTooOldLocalizedErrorMessageFor(string localizedPropName);

        /// <summary>
        /// Implement this method to get a localized error message if the value is in future for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetInFutureLocalizedErrorMessageFor(string localizedPropName);
    }
}
