using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Collections.Concurrent;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Default implementation of <see cref="IMetadataProvider"/> using the metadata attributes
    /// (<see cref="ClassDescriptionAttribute"/>, <see cref="DisplayAttribute"/>, <see cref="UseCaseDescriptionAttribute"/>,
    /// <see cref="MethodDescriptionAttribute"/>, <see cref="DataKindAttribute"/>, <see cref="ListColumnAttribute"/>,
    /// <see cref="LookupDisplayAttribute"/>, <see cref="VisibleWhenAttribute"/> and
    /// <see cref="ExcludeFromExportAttribute"/>). Metadata is built once per type and cached (shared by every
    /// instance of the provider).
    /// </summary>
    /// <remarks>
    /// <para>Texts are resolved by resource keys: any assembly that declares one of the description attributes above
    /// on the types or members it defines must declare at least one <see cref="DisplayResourcesAttribute"/>
    /// at assembly level; resource types are tried in ascending order. Building the metadata of such a type throws
    /// <see cref="InvalidOperationException"/> if the assembly declares none, or a resource type without a static
    /// ResourceManager property.</para>
    /// <para>Building the metadata of a type or an enum also checks its declarations
    /// (<see cref="Conventions.DomainConventions.ValidateType(System.Type)"/>, <see cref="Conventions.DomainConventions.ValidateEnum"/>)
    /// and throws <see cref="InvalidOperationException"/> listing every violation. A failed build is not cached:
    /// it throws again on the next request.</para>
    /// <para>The caches are process wide and keyed by type (as are the resource, enum and type caches of the
    /// framework): an assembly whose types have metadata cannot be unloaded, so plugins are not unloadable.</para>
    /// </remarks>
    [DefaultServiceImplementation(typeof(IMetadataProvider))]
    public class DefaultMetadataProvider : IMetadataProvider
    {
        /// <summary>
        /// The member of a main menu text: the text key <c>Reports</c> is the resource entry <c>Reports_MenuText</c>.
        /// </summary>
        public const string MenuTextMember = "MenuText";
        private static readonly ConcurrentDictionary<Type, EntityMetadata> _entityCache
            = new ConcurrentDictionary<Type, EntityMetadata>();
        private static readonly ConcurrentDictionary<Type, UseCaseMetadata> _useCaseCache
            = new ConcurrentDictionary<Type, UseCaseMetadata>();
        private static readonly ConcurrentDictionary<Type, EnumMetadata> _enumCache
            = new ConcurrentDictionary<Type, EnumMetadata>();


        /// <inheritdoc cref="IMetadataProvider.GetEntityMetadata" />
        public IEntityMetadata GetEntityMetadata(Type entityType)
        {
            if (null == entityType) throw new ArgumentNullException(nameof(entityType));
            return GetDefaultEntityMetadata(entityType);
        }

        /// <inheritdoc cref="IMetadataProvider.GetEntityMetadata" />
        public IEntityMetadata GetEntityMetadata<T>()
        {
            return GetDefaultEntityMetadata<T>();
        }

        /// <inheritdoc cref="IMetadataProvider.GetUseCaseMetadata" />
        public IUseCaseMetadata GetUseCaseMetadata(Type useCaseType)
        {
            if (null == useCaseType) throw new ArgumentNullException(nameof(useCaseType));
            return GetDefaultUseCaseMetadata(useCaseType);
        }

        /// <inheritdoc cref="IMetadataProvider.GetUseCaseMetadata" />
        public IUseCaseMetadata GetUseCaseMetadata<T>()
        {
            return GetDefaultUseCaseMetadata<T>();
        }

        /// <inheritdoc cref="IMetadataProvider.GetEnumMetadata(Type)" />
        public IEnumMetadata GetEnumMetadata(Type enumType) => GetDefaultEnumMetadata(enumType);

        /// <inheritdoc cref="IMetadataProvider.GetEnumMetadata{TEnum}" />
        public IEnumMetadata GetEnumMetadata<TEnum>() => GetDefaultEnumMetadata(typeof(TEnum));

        /// <inheritdoc cref="IMetadataProvider.GetMenuText" />
        public string GetMenuText(Type owner, string key)
        {
            if (null == owner) throw new ArgumentNullException(nameof(owner));
            return ResourceResolver.Resolve(owner.Assembly, key, MenuTextMember);
        }


        internal static IEnumMetadata GetDefaultEnumMetadata(Type enumType)
        {
            if (null == enumType) throw new ArgumentNullException(nameof(enumType));

            var type = enumType.UnwrapNullable();
            if (!type.IsEnum) throw new ArgumentException(
                $"Type {enumType.FullName} is not an enum type.", nameof(enumType));

            return _enumCache.GetOrAdd(type, t => new EnumMetadata(t));
        }

        internal static IEntityMetadata GetDefaultEntityMetadata(Type entityType)
        {
            if (null == entityType) throw new ArgumentNullException(nameof(entityType));
            return _entityCache.GetOrAdd(entityType, t => new EntityMetadata(t));
        }

        internal static IEntityMetadata GetDefaultEntityMetadata<T>()
        {
            return GetDefaultEntityMetadata(typeof(T));
        }

        private static IUseCaseMetadata GetDefaultUseCaseMetadata(Type useCaseType)
        {
            return _useCaseCache.GetOrAdd(useCaseType, t => new UseCaseMetadata(t));
        }

        private static IUseCaseMetadata GetDefaultUseCaseMetadata<T>()
        {
            return GetDefaultUseCaseMetadata(typeof(T));
        }
    }
}
