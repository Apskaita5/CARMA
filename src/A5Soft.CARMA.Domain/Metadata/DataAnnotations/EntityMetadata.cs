using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Conventions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// A metadata description for an entity type using the metadata attributes (<see cref="ClassDescriptionAttribute"/>,
    /// <see cref="DisplayAttribute"/> etc.).
    /// </summary>
    /// <remarks>Building it checks the declarations of the type first (<see cref="DomainConventions.ValidateType(System.Type)"/>)
    /// and throws <see cref="InvalidOperationException"/> listing every violation.</remarks>
    internal class EntityMetadata : IEntityMetadata
    {
        #region Fields

        private readonly ClassDescriptionAttribute _descriptionAttribute = null;
        private readonly Assembly _descriptionAssembly = null;
        private readonly HashSet<string> _allPropertyNames;

        #endregion

        #region Initialization

        internal EntityMetadata(Type entityType)
        {
            if (null == entityType) throw new ArgumentNullException(nameof(entityType));
            if ((!entityType.IsClass && !entityType.IsInterface) || entityType == typeof(string))
                throw new ArgumentException(
                "Metadata can only be defined for classes or interfaces.", nameof(entityType));

            var violations = DomainConventions.ValidateType(entityType);
            if (violations.Count > 0) throw new InvalidOperationException(
                ConventionViolation.Format($"Metadata of {entityType.FullName}", violations));

            EntityType = entityType;
            _descriptionAttribute = FindClassDescription(entityType, out var declaredOn);
            if (null != _descriptionAttribute)
            {
                _descriptionAssembly = declaredOn.Assembly;
                ResourceResolver.EnsureConfigured(_descriptionAssembly);
            }

            var relevantProperties = GetRelevantProperties(entityType);

            var properties = relevantProperties.ToDictionary(k => k.Name,
                v => (IPropertyMetadata)new PropertyMetadata(entityType, v), StringComparer.Ordinal);

            Properties = new ReadOnlyDictionary<string, IPropertyMetadata>(properties);

            PropertyNames = relevantProperties
                .Select((p, i) => (Name: p.Name, Index: i))
                .OrderBy(p => properties[p.Name].GetDisplayOrder())
                .ThenBy(p => p.Index)
                .Select(p => p.Name)
                .ToList().AsReadOnly();

            // every other instance property, of any visibility (and of the interfaces an interface extends); an
            // explicit interface implementation also by its short name
            var allProperties = entityType.GetPropertiesInHierarchy()
                .Concat(entityType.IsInterface
                    ? entityType.GetInterfaces().SelectMany(i => i.GetProperties())
                    : Enumerable.Empty<PropertyInfo>());
            var known = new HashSet<string>(PropertyNames, StringComparer.Ordinal);
            IgnoredPropertyNames = allProperties
                .SelectMany(p => p.Name.Contains('.')
                    ? new[] { p.Name, p.Name.Substring(p.Name.LastIndexOf('.') + 1) }
                    : new[] { p.Name })
                .Where(n => !known.Contains(n))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToList().AsReadOnly();
            _allPropertyNames = new HashSet<string>(known.Concat(IgnoredPropertyNames), StringComparer.Ordinal);

            var relevantMethods = entityType.GetMethods(
                    BindingFlags.Instance | BindingFlags.Public)
                .Select(m => (Method: m,
                    Attribute: m.GetCustomAttributes<MethodDescriptionAttribute>(true)
                        .FirstOrDefault()))
                .Where(m => null != m.Attribute)
                .GroupBy(m => m.Method.Name)
                .Select(g => g.First())
                .ToDictionary(k => k.Method.Name,
                    v => new MethodMetadata(entityType, v.Method, v.Attribute) as IMethodMetadata);

            Methods = new ReadOnlyDictionary<string, IMethodMetadata>(relevantMethods);

            if (entityType.IsLookup()) LookupDisplay = new LookupDisplayMetadata(
                entityType.GetCustomAttribute<LookupDisplayAttribute>(true), Properties);
        }

        #endregion

        #region Properties

        /// <inheritdoc cref="IEntityMetadata.EntityType" />
        public Type EntityType { get; }

        /// <inheritdoc cref="IEntityMetadata.Properties" />
        public ReadOnlyDictionary<string, IPropertyMetadata> Properties { get; }

        /// <inheritdoc cref="IEntityMetadata.PropertyNames" />
        public IReadOnlyList<string> PropertyNames { get; }

        /// <inheritdoc cref="IEntityMetadata.IgnoredPropertyNames" />
        public IReadOnlyList<string> IgnoredPropertyNames { get; }

        /// <inheritdoc cref="IEntityMetadata.Methods" />
        public ReadOnlyDictionary<string, IMethodMetadata> Methods { get; }

        /// <inheritdoc cref="IEntityMetadata.LookupDisplay" />
        public ILookupDisplayMetadata LookupDisplay { get; }

        #endregion

        #region IEntityMetadata Methods

        /// <inheritdoc cref="IEntityMetadata.GetPropertyMetadata" />
        public IPropertyMetadata GetPropertyMetadata(string propertyName)
        {
            if (null == propertyName) return null;
            return Properties.TryGetValue(propertyName, out var result) ? result : null;
        }

        /// <inheritdoc cref="IEntityMetadata.HasProperty" />
        public bool HasProperty(string propertyName)
            => null != propertyName && _allPropertyNames.Contains(propertyName);

        /// <inheritdoc cref="IEntityMetadata.GetDisplayNameForNew" />
        public string GetDisplayNameForNew()
            => Resolve(ClassDescriptionAttribute.NameForNewMember) ?? EntityType.Name.SplitCamelCase();

        /// <inheritdoc cref="IEntityMetadata.GetDisplayNameForOld" />
        public string GetDisplayNameForOld()
            => Resolve(ClassDescriptionAttribute.NameForOldMember) ?? EntityType.Name.SplitCamelCase();

        /// <inheritdoc cref="IEntityMetadata.GetHelpUri" />
        public string GetHelpUri() => Resolve(ClassDescriptionAttribute.HelpUriMember) ?? string.Empty;

        /// <summary>
        /// Finds the <see cref="ClassDescriptionAttribute"/> of a type: on the type itself, else on the most specific of
        /// its domain object interfaces (incl. inherited ones) that declare one. Not inherited through base classes: an
        /// inherited class is a different entity.
        /// </summary>
        /// <param name="entityType">the type described (a class or an interface)</param>
        /// <param name="declaredOn">the type that declares the attribute found</param>
        /// <param name="ambiguous">the unrelated interfaces declaring one, if more than one; otherwise empty</param>
        internal static ClassDescriptionAttribute FindClassDescription(Type entityType, out Type declaredOn,
            out IReadOnlyList<Type> ambiguous)
            => entityType.GetTypeAttributeWithInterfaces<ClassDescriptionAttribute>(
                t => typeof(IDomainObject).IsAssignableFrom(t), out declaredOn, out ambiguous);

        /// <inheritdoc cref="FindClassDescription(Type, out Type, out IReadOnlyList{Type})"/>
        internal static ClassDescriptionAttribute FindClassDescription(Type entityType, out Type declaredOn)
            => FindClassDescription(entityType, out declaredOn, out _);

        /// <summary>
        /// Gets the public instance properties that have metadata: all but those marked
        /// <see cref="IgnorePropertyMetadataAttribute"/>.
        /// </summary>
        internal static List<PropertyInfo> GetRelevantProperties(Type entityType)
            => entityType.GetPublicProperties(
                p => null == p.GetCustomAttributeWithInheritance<IgnorePropertyMetadataAttribute>()
                    && p.GetIndexParameters().Length < 1)
                .ToList();

        private string Resolve(string member)
        {
            if (null == _descriptionAttribute) return null;
            return ResourceResolver.Resolve(_descriptionAssembly, _descriptionAttribute.Key, member);
        }

        #endregion
    }
}
