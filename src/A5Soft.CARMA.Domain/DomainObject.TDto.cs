using System;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// A base class for a domain object that has no identity (a domain singleton or an editable
    /// container, e.g. query criteria or command parameters), with its DTO in the signature.
    /// </summary>
    /// <typeparam name="T">a type of the domain object itself (CRTP)</typeparam>
    /// <typeparam name="TDto">a type of the DTO of the domain object</typeparam>
    /// <remarks>
    /// <para>The compiler enforces the whole contract: the domain object produces its DTO
    /// (<see cref="ToDto"/> is abstract), the DTO rebuilds the domain object
    /// (<see cref="IDomainObjectDto{T}.ToEntity"/> is abstract on the DTO), and the DTO is
    /// paired with this very type (<typeparamref name="TDto"/> is constrained to a DTO of
    /// <typeparamref name="T"/>).</para>
    /// </remarks>
    public abstract class DomainObject<T, TDto> : DomainObject<T>, IDtoSerializable<TDto>
        where T : DomainObject<T, TDto>
        where TDto : class, IDomainObjectDto<T>
    {
        /// <summary>
        /// Creates a new domain object instance.
        /// </summary> 
        /// <param name="context">an app execution context</param>
        protected DomainObject(IDomainContext context)
            : base(context) { }

        /// <summary>
        /// Creates a domain object instance from its DTO, restoring the state it had when
        /// the DTO was taken.
        /// </summary>
        /// <param name="dto">a DTO to take the state from; the derived class copies the data</param>
        /// <param name="context">an app execution context</param>
        /// <exception cref="ArgumentNullException">the DTO is null</exception>
        /// <remarks>Restores the own state only (<see cref="IDomainObjectDto.IsDirty"/>). Children are restored from
        /// their own DTOs, and the cascading <see cref="ITrackState.IsDirty"/> follows from them. The derived class
        /// assigns its fields directly (never through the property setters, which would mark it dirty), and calls
        /// <see cref="DomainObject{T}.RegisterCurrentChildValues"/> after assigning its child fields. Restores what the
        /// DTO says, as it is: a DTO a client sent is a claim (its state flag and data), so the instance rebuilt from it
        /// is untrusted, and a use case merges it into a trusted instance (see <see cref="DomainObject{T}"/>). The rules
        /// are not checked (<see cref="ITrackState.IsValid"/> is true until <see cref="ITrackState.CheckRules"/>
        /// runs).</remarks>
        protected DomainObject(TDto dto, IDomainContext context)
            : base(context)
        {
            if (null == dto) throw new ArgumentNullException(nameof(dto));

            MarkClean();
            if (dto.IsDirty) MarkDirty(true);
        }

        /// <summary>
        /// Creates a new domain object based on another one ("copy as new"; see
        /// <see cref="DomainObject{T}(T)"/>).
        /// </summary>
        /// <param name="source">a domain object to copy</param>
        protected DomainObject(T source) : base(source) { }


        /// <inheritdoc />
        public abstract TDto ToDto();
    }
}
