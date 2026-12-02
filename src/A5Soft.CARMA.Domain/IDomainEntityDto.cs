namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// A contract of the DTO of a domain entity of type <typeparamref name="T"/>: a domain
    /// object that is one of many, identified by a <see cref="DomainEntityIdentity{T}"/>.
    /// </summary>
    /// <typeparam name="T">a type of the domain entity the DTO carries data for</typeparam>
    /// <remarks>
    /// <para>Not covariant: <see cref="DomainEntityIdentity{T}"/> is a class, so <see cref="Id"/> is not variance
    /// safe.</para>
    /// <para>The identities say what a DTO describes: with <see cref="Id"/>, a stored entity (an update for a
    /// repository); without, a new one (an insert), under <see cref="PresetId"/> if one is preset. A repository decides
    /// by them alone. A DTO a client sent is a claim: a use case never passes it to a repository as it came, but
    /// merges it into a trusted entity (see <see cref="DomainObject{T}"/>).</para>
    /// </remarks>
    public interface IDomainEntityDto<T> : IDomainObjectDto<T>
        where T : class
    {
        /// <summary>
        /// Gets an identity of the stored domain entity: a DTO with one describes an existing entity, and is an
        /// update for a repository; null for a new entity.
        /// </summary>
        DomainEntityIdentity<T> Id { get; }

        /// <summary>
        /// Gets the identity preset for the insert of a new domain entity (see
        /// <see cref="DomainEntity{T}.SetId"/>): a repository inserts the entity under it rather than generating one,
        /// and fails if it exists already (never an upsert); null for none. Never set together with <see cref="Id"/>;
        /// a repository returns the DTO of the entity inserted with <see cref="Id"/> set and this cleared.
        /// </summary>
        DomainEntityIdentity<T> PresetId { get; }
    }
}
