using A5Soft.CARMA.Domain.Reflection;
using System;

namespace A5Soft.CARMA.Application.Caching
{
    /// <summary>
    /// Helpers for the <see cref="IClientCache"/>.
    /// </summary>
    public static class ClientCacheExtensions
    {
        /// <summary>
        /// Drops every value that depends on an entity (or domain singleton) type or on any of its child entity types,
        /// at any depth (<see cref="DomainTypes.GetChildEntityTypes"/>): a change to the entity changes its children, so
        /// e.g. a lookup of the tax rates of the settings is dropped when the settings are updated.
        /// </summary>
        /// <remarks>A child type is the declared type of a child field or of a child list's items only, not its
        /// subclasses: a lookup over a subclass child (e.g. a cash payment in a list of payments) is not dropped with
        /// the parent, so drop it yourself (<see cref="IClientCache.InvalidateEntity"/>).</remarks>
        /// <param name="cache">the client cache</param>
        /// <param name="entityType">the entity or domain singleton type changed</param>
        /// <exception cref="ArgumentNullException">the cache or the type is null</exception>
        public static void InvalidateEntityWithChildren(this IClientCache cache, Type entityType)
        {
            if (null == cache) throw new ArgumentNullException(nameof(cache));
            if (null == entityType) throw new ArgumentNullException(nameof(entityType));

            cache.InvalidateEntity(entityType);
            foreach (var child in entityType.GetChildEntityTypes()) cache.InvalidateEntity(child);
        }
    }
}
