using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Linq;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Default implementation of an url validation rule.
    /// </summary>
    public abstract class UrlRuleBase : PropertyValidationRuleBase<IRuleMetadata>,
        IUrlRule
    {
        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, IRuleMetadata ruleMetadata)
        {
            if (propertyMetadata.PropertyType != typeof(string)) throw new ArgumentException(
                    $"Cannot handle non string values ({propertyMetadata.Name}: {propertyMetadata.PropertyType.FullName}).",
                    nameof(propertyMetadata));

            if (value is string url)
            {
                if (url.IsNullOrWhiteSpace() || IsValidUrl(url)) return null;

                return ValueHelpers.EnsureMessage(this, nameof(GetLocalizedErrorMessageFor),
                    GetLocalizedErrorMessageFor(propertyMetadata.GetDisplayName()));
            }

            return null;
        }

        /// <summary>
        /// Implement this method to get a localized error message for current culture.
        /// </summary>
        /// <param name="localizedPropName">a localized name of the property that is invalid</param>
        /// <returns>a localized error message for current culture</returns>
        protected abstract string GetLocalizedErrorMessageFor(string localizedPropName);


        /// <summary>
        /// Gets a value indicating whether a value is an absolute http, https or ftp URL with a host, without white
        /// space or control characters.
        /// </summary>
        /// <param name="url">the value to check</param>
        /// <returns>true if valid</returns>
        public static bool IsValidUrl(string url)
        {
            if (string.IsNullOrEmpty(url) || url.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))) return false;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Host.Length < 1) return false;

            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeFtp;
        }
    }
}
