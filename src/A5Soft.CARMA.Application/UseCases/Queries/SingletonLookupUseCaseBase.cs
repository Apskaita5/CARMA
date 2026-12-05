using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace A5Soft.CARMA.Application.UseCases.Queries
{
    /// <summary>
    /// Fetches a singleton lookup: a read-only view of a domain singleton (a profile, settings), kept in the scope's
    /// client cache like a lookup. Does not change state, so it can be cancelled.
    /// Interface method: <c>Task&lt;TResult&gt; FetchAsync(CancellationToken cancellationToken = default)</c>.
    /// </summary>
    /// <typeparam name="TAppContext">the app's application context interface</typeparam>
    /// <typeparam name="TIdentity">the app's identity type</typeparam>
    /// <typeparam name="TSingleton">the domain singleton viewed</typeparam>
    /// <typeparam name="TResult">the type of the singleton lookup</typeparam>
    /// <remarks>
    /// <para>A result fetched from a remote server is kept under its type for the lifetime its
    /// <see cref="ClientCacheLifetimeAttribute"/> sets (else the cache's default), and dropped when
    /// <typeparamref name="TSingleton"/> is updated by a use case of the scope
    /// (<see cref="Entities.UpdateSingletonUseCaseBase{TAppContext,TIdentity,TSingleton}"/>). A local run is never
    /// cached. A cached result is served without asking the server, so without authorizing again (see
    /// <see cref="Caching.IClientCache"/>).</para>
    /// <para>The result is shared by everyone who gets it: never change it (its shape makes that hard, see
    /// <see cref="SingletonLookupBase{TSingleton}"/>).</para>
    /// </remarks>
    public abstract class SingletonLookupUseCaseBase<TAppContext, TIdentity, TSingleton, TResult>
        : AuthorizedUseCaseBase<TAppContext, TIdentity>
        where TAppContext : class, IApplicationContext
        where TIdentity : CarmaIdentity
        where TSingleton : DomainObject<TSingleton>
        where TResult : SingletonLookupBase<TSingleton>
    {
        /// <inheritdoc />
        protected SingletonLookupUseCaseBase(TAppContext context) : base(context) { }


        /// <summary>
        /// Fetches the singleton lookup: the cached one, if the scope's client cache holds a current one.
        /// </summary>
        /// <param name="cancellationToken">a token to cancel the fetch</param>
        /// <returns>the singleton lookup; shared, never change it</returns>
        /// <exception cref="InvalidOperationException">the implementation fetched nothing (null)</exception>
        public Task<TResult> FetchAsync(CancellationToken cancellationToken = default)
        {
            return RunCachedReadOnlyAsync(typeof(TResult),
                ClientCacheLifetimeAttribute.GetLifetime(typeof(TResult)) ?? Context.ClientCache.DefaultLifetime,
                typeof(TSingleton), (dp, ct) => dp.FetchAsync<TResult>(GetType(), ct), FetchLocallyAsync,
                cancellationToken);
        }

        /// <summary>
        /// Gets the metadata of the singleton lookup, for the form. Local.
        /// </summary>
        public IEntityMetadata GetResultMetadata() => GetMetadataFor<TResult>();


        /// <summary>
        /// Fetches the singleton lookup, e.g. from its repository; one with the defaults if the singleton is not
        /// persisted yet. Never null.
        /// </summary>
        /// <param name="cancellationToken">a token to cancel the fetch</param>
        protected abstract Task<TResult> DoFetchAsync(CancellationToken cancellationToken);


        private async Task<TResult> FetchLocallyAsync(CancellationToken cancellationToken)
        {
            return await DoFetchAsync(cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException($"{GetType().FullName} fetched no {typeof(TResult).Name} (null): " +
                    $"{nameof(DoFetchAsync)} returns one with the defaults if the singleton is not persisted yet.");
        }
    }
}
