using A5Soft.CARMA.Domain.Metadata;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// The other properties a rule reads, by the names in its metadata.
    /// </summary>
    internal static class RuleProperties
    {
        public static IPropertyMetadata Get(IEntityMetadata entityMetadata, string propertyName)
            => entityMetadata.GetPropertyMetadata(propertyName) ?? throw new InvalidOperationException(
                $"No metadata for property {propertyName} on type {entityMetadata.EntityType.FullName}.");

        /// <summary>
        /// Gets the country a string property holds: trimmed; empty when not set.
        /// </summary>
        public static string GetCountry(object instance, IEntityMetadata entityMetadata, string propertyName)
        {
            var value = Get(entityMetadata, propertyName).GetValue(instance);
            return value is string country ? country.Trim() : string.Empty;
        }
    }
}
