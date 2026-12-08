using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules
{
    /// <summary>
    /// An attribute that adds a file extension validation rule.
    /// </summary>
    /// <remarks>Checks the value of the property (a size, an extension) as a client sets it, not a file: the server
    /// checks the content it receives itself.</remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class FileExtensionAttribute : PropertyValidationAttribute, IFileExtensionRuleMetadata, IConstraintSource
    {
        /// <summary>
        /// (allowed) file extension rule
        /// </summary>
        /// <param name="allowedTypes">a list of allowed file types</param>
        public FileExtensionAttribute(params FileType[] allowedTypes)
            : base(typeof(IFileExtensionRule), RuleSeverity.Error)
        {
            if (null == allowedTypes || allowedTypes.Length < 1) throw new ArgumentNullException(nameof(allowedTypes));

            AllowedTypes = allowedTypes;
            NullIsValid = true;
        }


        /// <inheritdoc cref="IFileExtensionRuleMetadata.AllowedTypes"/>
        public FileType[] AllowedTypes { get; }


        /// <inheritdoc cref="IConstraintSource.ApplyTo"/>
        public void ApplyTo(PropertyConstraintsBuilder builder)
        {
            if (null == builder) throw new ArgumentNullException(nameof(builder));
            builder.SetAllowedFileTypes(AllowedTypes);
        }
    }
}
