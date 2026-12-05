using A5Soft.CARMA.Application.Authorization;
using A5Soft.CARMA.Domain;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace A5Soft.CARMA.Application
{
    /// <summary>
    /// Fetches lookup lists on behalf of a use case: the only way a lookup is fetched. Implemented by the app,
    /// deriving from <see cref="GenericLookupService"/> and marked
    /// <c>[DefaultServiceImplementation(typeof(ILookupService))]</c>.
    /// </summary>
    /// <remarks>
    /// <para>A user never calls it directly, nor does a use case: use cases call it through
    /// <see cref="AuthorizedUseCaseBase{TAppContext,TIdentity}.FetchLookupAsync{TLookup,TEntity}"/>, which passes
    /// their own type as the requester (and which the <see cref="Domain.Conventions.CarmaRules.LookupDeclared"/>
    /// convention checks). A fetch is allowed if the requester is a use case that lists the lookup
    /// in its <see cref="UseCaseAttribute.LookupTypes"/> and the scope's identity may invoke it, so the interface
    /// itself allows anonymous calls.</para>
    /// <para>The lookups are returned as a <see cref="LookupCache{TEntity,TLookup}"/>: read-only (it may be cached and
    /// shared), with a lookup by id. For a WinForms binding, which needs an IList, bind a copy
    /// (<c>cache.ToList()</c>).</para>
    /// <para>The attribute is right here: the lookup service authorizes each request itself,
    /// by the use case that asks for the lookup. Yet the server authorizes every remote call
    /// by its interface. In this case it shouldn't, because the service does it by itself.
    /// Hence [AllowAnonymous]</para>
    /// </remarks>
    [RemoteService(ServiceLifetime.Scoped)]
    [AllowAnonymous]
    public interface ILookupService
    {
        /// <summary>
        /// Fetches a lookup list on behalf of a use case.
        /// </summary>
        /// <typeparam name="TLookup">the type of the lookup</typeparam>
        /// <typeparam name="TEntity">the type of the entity the lookup refers to</typeparam>
        /// <param name="requesterType">the type of the use case that requests the lookup</param>
        /// <param name="cancellationToken">a token to cancel the fetch</param>
        /// <returns>the lookups, read-only: they may be cached and shared</returns>
        /// <remarks>The cache crosses the data portal as a JSON array of the lookups, and is rebuilt by its
        /// constructor (which checks the items again).</remarks>
        [RemoteMethod]
        Task<LookupCache<TEntity, TLookup>> FetchAsync<TLookup, TEntity>(Type requesterType,
            CancellationToken cancellationToken = default)
            where TLookup : LookupBase<TEntity>
            where TEntity : class, IDomainEntity<TEntity>;
    }
}
