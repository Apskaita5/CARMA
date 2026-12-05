using A5Soft.CARMA.Domain;
using System;

namespace A5Soft.CARMA.Application.Caching
{
    /// <summary>
    /// The client's cache of values fetched from the server, for the scope: lookups and singleton lookups
    /// (<see cref="SingletonLookupBase{TSingleton}"/>). Each value expires after its own lifetime
    /// (<see cref="ClientCacheLifetimeAttribute"/>, else <see cref="DefaultLifetime"/>). No other query result is
    /// cached.
    /// </summary>
    /// <remarks>
    /// <para>Scoped: a scope's identity is fixed, so another user or tenant starts with an empty cache. The cache
    /// also empties itself when the scope's identity changes within the scope (e.g. its permissions).</para>
    /// <para>The values are shared by everyone who gets them: never change one. A value is kept under a type: a
    /// lookup list under its lookup type, a singleton lookup under its type; and it depends on an entity type: a
    /// lookup on the entity it refers to, a singleton lookup on its domain singleton. So the use case that creates,
    /// updates or deletes the entity (or updates the singleton) drops it (<see cref="InvalidateEntity"/>).</para>
    /// <para>A value fetched while the cache was changed (a value dropped, the identity changed) may already be
    /// stale, or another identity's: so a caller reads <see cref="Version"/> before it fetches, and passes it to
    /// <see cref="Set{T}"/>, which keeps nothing if the version has changed since.</para>
    /// <para>A cached value is served without asking the server, so without authorizing again: a permission revoked
    /// takes effect when the value expires or the identity changes (the value is on the client already). Turn caching
    /// off for a type that must follow every change (<c>[ClientCacheLifetime(0)]</c>).</para>
    /// <para>The use case bases use it in the remote branch only; a use case or service may use it for anything
    /// else worth keeping on the client for a while.</para>
    /// </remarks>
    [Service(ServiceLifetime.Scoped)]
    public interface IClientCache
    {
        /// <summary>
        /// Gets the lifetime of a value whose type does not set one: 10 minutes by default.
        /// </summary>
        TimeSpan DefaultLifetime { get; }

        /// <summary>
        /// Gets the cache's version: it changes whenever a value is dropped (<see cref="Invalidate"/>,
        /// <see cref="InvalidateEntity"/>, <see cref="Clear"/>, an identity change). Read it before fetching a value to
        /// keep, and pass it to <see cref="Set{T}"/>.
        /// </summary>
        long Version { get; }

        /// <summary>
        /// Gets a value that has not expired.
        /// </summary>
        /// <typeparam name="T">the type of the value</typeparam>
        /// <param name="key">the type the value is kept under</param>
        /// <param name="value">the value; default if there is none</param>
        /// <returns>true if the cache holds a current value of the type for the key</returns>
        bool TryGet<T>(Type key, out T value);

        /// <summary>
        /// Keeps a value for a while, unless the cache has changed since it was fetched. A value already held for the
        /// key is replaced.
        /// </summary>
        /// <typeparam name="T">the type of the value</typeparam>
        /// <param name="key">the type to keep the value under</param>
        /// <param name="value">the value; null is not kept</param>
        /// <param name="lifetime">how long to keep it; zero or less keeps nothing</param>
        /// <param name="version">the <see cref="Version"/> read before the value was fetched: if it has changed since,
        /// nothing is kept (the value may be stale, or another identity's)</param>
        /// <param name="entityType">the entity type the value depends on, if any: <see cref="InvalidateEntity"/> drops
        /// it (a lookup depends on the entity it refers to)</param>
        /// <returns>true if the value is kept</returns>
        bool Set<T>(Type key, T value, TimeSpan lifetime, long version, Type entityType = null);

        /// <summary>
        /// Drops the value kept under a type, if any.
        /// </summary>
        /// <param name="key">the type the value is kept under, e.g. a lookup type</param>
        void Invalidate(Type key);

        /// <summary>
        /// Drops every value that depends on an entity type, e.g. after an entity of the type has been created,
        /// updated or deleted.
        /// </summary>
        /// <param name="entityType">the entity type</param>
        void InvalidateEntity(Type entityType);

        /// <summary>
        /// Drops every value.
        /// </summary>
        void Clear();
    }
}
