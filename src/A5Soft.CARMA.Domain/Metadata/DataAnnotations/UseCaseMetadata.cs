using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// A metadata description for a use case (type) using <see cref="UseCaseDescriptionAttribute"/>.
    /// </summary>
    public class UseCaseMetadata : IUseCaseMetadata
    {
        private readonly UseCaseDescriptionAttribute _descriptionAttribute = null;
        private readonly Assembly _assembly = null;


        internal UseCaseMetadata(Type useCaseType) 
        {
            if (null == useCaseType) throw new ArgumentNullException(nameof(useCaseType));
            if ((!useCaseType.IsClass && !useCaseType.IsInterface) || useCaseType == typeof(string))
                throw new ArgumentException(
                "Metadata can only be defined for classes or interfaces.", nameof(useCaseType));

            UseCaseType = useCaseType;
            _descriptionAttribute = FindDescription(useCaseType, out var declaredOn);
            if (null != _descriptionAttribute)
            {
                _assembly = declaredOn.Assembly;
                ResourceResolver.EnsureConfigured(_assembly);
            }
        }

        #region Interface Methods

        /// <inheritdoc cref="IUseCaseMetadata.UseCaseType" />
        public Type UseCaseType { get; }


        /// <inheritdoc cref="IUseCaseMetadata.GetButtonTitle" />
        public string GetButtonTitle()
            => Resolve(UseCaseDescriptionAttribute.ButtonTitleMember) ?? UseCaseType.Name.SplitCamelCase();

        /// <inheritdoc cref="IUseCaseMetadata.GetMenuTitle" />
        public string GetMenuTitle()
            => Resolve(UseCaseDescriptionAttribute.MenuTitleMember) ?? UseCaseType.Name.SplitCamelCase();

        /// <inheritdoc cref="IUseCaseMetadata.GetConfirmationQuestion" />
        public string GetConfirmationQuestion()
            => Resolve(UseCaseDescriptionAttribute.ConfirmationQuestionMember) ?? string.Empty;

        /// <inheritdoc cref="IUseCaseMetadata.GetBulkConfirmationQuestion" />
        public string GetBulkConfirmationQuestion()
            => Resolve(UseCaseDescriptionAttribute.BulkConfirmationQuestionMember) ?? string.Empty;

        /// <inheritdoc cref="IUseCaseMetadata.GetHelpUri" />
        public string GetHelpUri() => Resolve(UseCaseDescriptionAttribute.HelpUriMember) ?? string.Empty;

        /// <inheritdoc cref="IUseCaseMetadata.GetSuccessMessage" />
        public string GetSuccessMessage()
            => Resolve(UseCaseDescriptionAttribute.SuccessMessageMember) ?? string.Empty;

        #endregion

        #region Helper Methods

        /// <summary>
        /// Finds the <see cref="UseCaseDescriptionAttribute"/> of a use case: on the type itself, else on the most
        /// specific of its interfaces (incl. inherited ones) that declare one. Not inherited through base classes.
        /// </summary>
        /// <param name="useCaseType">the use case (a class or an interface)</param>
        /// <param name="declaredOn">the type that declares the attribute found</param>
        /// <param name="ambiguous">the unrelated interfaces declaring one, if more than one; otherwise empty</param>
        internal static UseCaseDescriptionAttribute FindDescription(Type useCaseType, out Type declaredOn,
            out IReadOnlyList<Type> ambiguous)
            => useCaseType.GetTypeAttributeWithInterfaces<UseCaseDescriptionAttribute>(
                null, out declaredOn, out ambiguous);

        /// <inheritdoc cref="FindDescription(Type, out Type, out IReadOnlyList{Type})"/>
        internal static UseCaseDescriptionAttribute FindDescription(Type useCaseType, out Type declaredOn)
            => FindDescription(useCaseType, out declaredOn, out _);

        private string Resolve(string member)
        {
            if (null == _descriptionAttribute) return null;
            return ResourceResolver.Resolve(_assembly, _descriptionAttribute.Key, member);
        }

        #endregion
    }
}
