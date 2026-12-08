using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Default implementation of IMethodMetadata using <see cref="MethodDescriptionAttribute"/>.
    /// </summary>
    internal class MethodMetadata : IMethodMetadata
    {
        private readonly MethodDescriptionAttribute _descriptionAttribute;
        private readonly Assembly _assembly;


        public MethodMetadata(Type entityType, MethodInfo method,
            MethodDescriptionAttribute descriptionAttribute)
        {
            EntityType = entityType ?? throw new ArgumentNullException(nameof(entityType));
            if (null == method) throw new ArgumentNullException(nameof(method));
            _descriptionAttribute = descriptionAttribute ?? throw new ArgumentNullException(nameof(descriptionAttribute));
            Name = method.Name;
            // the texts are the assembly's that declares the attribute (an override may inherit it from another)
            _assembly = (method.FindAttributeDeclaringMethod<MethodDescriptionAttribute>()?.DeclaringType
                ?? method.DeclaringType ?? entityType).Assembly;
            ResourceResolver.EnsureConfigured(_assembly);
        }


        /// <inheritdoc cref="IMethodMetadata.EntityType" />
        public Type EntityType { get; }

        /// <inheritdoc cref="IMethodMetadata.Name" />
        public string Name { get; }


        /// <inheritdoc cref="IMethodMetadata.GetDisplayName" />
        public string GetDisplayName()
            => ResourceResolver.Resolve(_assembly, _descriptionAttribute.Key,
                MethodDescriptionAttribute.NameMember) ?? Name.SplitCamelCase();
    }
}
