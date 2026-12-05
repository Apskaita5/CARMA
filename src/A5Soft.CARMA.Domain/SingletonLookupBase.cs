using System;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// Base for a singleton lookup: a read-only view of a domain singleton (a profile, settings), cached on the client
    /// like a lookup and served by a singleton lookup use case.
    /// </summary>
    /// <typeparam name="TSingleton">the domain singleton viewed: its update drops the cached view</typeparam>
    /// <remarks>
    /// <para>A singleton lookup follows the rules of <see cref="QueryResultBase"/>, and is shared: the client caches
    /// one per type for the scope (for the lifetime its ClientCacheLifetime attribute sets, or the cache's default)
    /// and drops it when <typeparamref name="TSingleton"/> is updated. So it is never changed: its properties are
    /// immutable values, lookups, query results, or read-only collection interfaces of such (e.g.
    /// <c>IReadOnlyList&lt;VatRate&gt;</c>, <c>IReadOnlyCollection&lt;string&gt;</c>), never a List or an array
    /// (see <see cref="Conventions.CarmaRules.ReadOnlyShape"/>).</para>
    /// <para>A list alone is never a singleton lookup: like its singleton, it is one class holding its lists.</para>
    /// </remarks>
    [Serializable]
    public abstract class SingletonLookupBase<TSingleton> : QueryResultBase
        where TSingleton : DomainObject<TSingleton>
    {
        /// <summary>For the repository's derived class.</summary>
        protected SingletonLookupBase() { }
    }
}
