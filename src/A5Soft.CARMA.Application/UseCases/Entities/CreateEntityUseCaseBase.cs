using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.Caching;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Threading.Tasks;

namespace A5Soft.CARMA.Application.UseCases.Entities
{
    /// <summary>
    /// Creates (inserts) a new entity (optionally inited by <see cref="InitNewEntityUseCaseBase{TAppContext,TIdentity,TEntity}"/>).
    /// </summary>
    /// <remarks>Create and update are separate use cases: they usually need different permissions, and an
    /// <c>IsNew</c> coming from the client cannot be trusted.</remarks>
    /// <typeparam name="TAppContext">the app's application context interface</typeparam>
    /// <typeparam name="TIdentity">the app's identity type</typeparam>
    /// <typeparam name="TEntity">the type of the entity</typeparam>
    public abstract class CreateEntityUseCaseBase<TAppContext, TIdentity, TEntity> : AuthorizedUseCaseBase<TAppContext, TIdentity>
        where TAppContext : class, IApplicationContext
        where TIdentity : CarmaIdentity
        where TEntity : class, IDomainEntity<TEntity>
    {
        /// <inheritdoc />
        protected CreateEntityUseCaseBase(TAppContext context) : base(context) { }


        /// <summary>
        /// Creates the entity.
        /// </summary>
        /// <param name="entity">the new entity</param>
        /// <returns>the entity as persisted</returns>
        public Task<TEntity> CreateAsync(TEntity entity)
        {
            if (null == entity) throw new ArgumentNullException(nameof(entity));

            return CreateCoreAsync(entity);
        }

        /// <summary>
        /// Drops what the change may have made stale from the scope's client cache, once the call has ended, whether it
        /// succeeded or not (a call that failed on the way back may have been committed): by default the lookups of the
        /// entity and of its child entities (<see cref="ClientCacheExtensions.InvalidateEntityWithChildren"/>).
        /// Override to drop more, calling the base.
        /// </summary>
        protected virtual void InvalidateClientCache() => Context.ClientCache.InvalidateEntityWithChildren(typeof(TEntity));


        private async Task<TEntity> CreateCoreAsync(TEntity entity)
        {
            try
            {
                return await RunAsync(dp => dp.FetchAsync<TEntity, TEntity>(GetType(), entity),
                    () => CreateLocallyAsync(entity), entity, nameof(CreateAsync))
                    .ConfigureAwait(false);
            }
            finally
            {
                InvalidateClientCache();
            }
        }


        /// <summary>
        /// Gets the metadata of the entity, for the form. Local.
        /// </summary>
        public IEntityMetadata GetMetadata() => GetMetadataFor<TEntity>();


        /// <summary>
        /// Validates the entity, which comes from the client (CheckRules; the app's ValidationException), persists
        /// it as new and returns it as persisted.
        /// </summary>
        /// <param name="untrusted">the entity as received</param>
        /// <remarks>The entity received is untrusted: the implementation creates a trusted new instance, merges the
        /// untrusted data into it (taking its preset identity, if any, only for a type meant to have one), checks its
        /// rules, and persists that instance, never the untrusted one. The base has checked that it is new.</remarks>
        protected abstract Task<TEntity> DoCreateAsync(TEntity untrusted);


        private Task<TEntity> CreateLocallyAsync(TEntity untrusted)
        {
            // only a new entity is created: one with an identity of a stored entity would be an update in disguise
            if (!untrusted.IsNew) throw new ArgumentException(
                $"An existing entity ({untrusted.Id}) cannot be created: only a new one is.", nameof(untrusted));

            return DoCreateAsync(untrusted);
        }
    }
}
