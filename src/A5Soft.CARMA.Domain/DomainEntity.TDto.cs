using System;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// A base class for a domain entity, with its DTO in the signature.
    /// </summary>
    /// <typeparam name="T">a type of the domain entity itself</typeparam>
    /// <typeparam name="TDto">a type of the DTO of the domain entity</typeparam>
    /// <remarks>
    /// <para>The compiler enforces the whole contract: the domain entity produces its DTO
    /// (<see cref="ToDto"/> is abstract), the DTO rebuilds the domain entity
    /// (<see cref="IDomainObjectDto{T}.ToEntity"/> is abstract on the DTO), and the DTO is
    /// paired with this very type (<typeparamref name="TDto"/> is constrained to a DTO of
    /// <typeparamref name="T"/>).</para>
    /// <para>Declare the DTO as a nested class: <c>public class Invoice :
    /// DomainEntity&lt;Invoice, Invoice.Dto&gt;</c>.</para>
    /// <para>The constructor taking the DTO replaces the one taking an identity.</para>
    /// </remarks>
    public abstract class DomainEntity<T, TDto> : DomainEntity<T>, IDtoSerializable<TDto>
        where T : DomainEntity<T, TDto>
        where TDto : class, IDomainEntityDto<T>
    {
        /// <summary>
        /// Creates a new domain entity instance.
        /// </summary>
        /// <param name="context">an app execution context</param>
        protected DomainEntity(IDomainContext context)
            : base(context) { }

        /// <summary>
        /// Creates a domain entity instance from its DTO, restoring the identity and the state
        /// it had when the DTO was taken.
        /// </summary>
        /// <param name="dto">a DTO to take the identity and the state from</param>
        /// <param name="context">an app execution context</param>
        /// <exception cref="ArgumentNullException">the DTO is null</exception>
        /// <exception cref="ArgumentException">the DTO has both an identity and a preset identity</exception>
        /// <exception cref="InvalidOperationException">the DTO has a preset identity, which the entity type does not
        /// allow</exception>
        /// <remarks>
        /// <para>A DTO with an identity (<see cref="IDomainEntityDto{T}.Id"/>) describes a stored domain entity: it
        /// is restored as existing, dirty as the DTO says (<see cref="IDomainObjectDto.IsDirty"/>).</para>
        /// <para>A DTO without one describes a new domain entity: it is restored as a new instance, which is always
        /// dirty, whatever the DTO flag says; with the identity preset for its insert, if any
        /// (<see cref="IDomainEntityDto{T}.PresetId"/>, <see cref="DomainEntity{T}.SetId"/>).</para>
        /// <para>A preset identity is refused unless the entity type allows one
        /// (<see cref="DomainEntity{T}.AllowPresetIdentity"/>).</para>
        /// <para>Restores what the DTO says, as it is: a DTO a client sent is a claim (its identities, state flag and
        /// data), so the instance rebuilt from it is untrusted, and a use case merges it into a trusted instance (see
        /// <see cref="DomainObject{T}"/>). The rules are not checked (<see cref="ITrackState.IsValid"/> is true until
        /// <see cref="ITrackState.CheckRules"/> runs).</para>
        /// <para>Restores the own state only. Children are restored from their own DTOs,
        /// and the cascading <see cref="ITrackState.IsDirty"/> follows from them. The derived class assigns its fields
        /// directly (never through the property setters, which would mark it dirty), and calls
        /// <see cref="DomainObject{T}.RegisterCurrentChildValues"/> after assigning its child fields.</para>
        /// </remarks>
        protected DomainEntity(TDto dto, IDomainContext context)
            : base(context)
        {
            if (null == dto) throw new ArgumentNullException(nameof(dto));
            if (null != dto.Id && null != dto.PresetId) throw new ArgumentException(
                $"A DTO has either the identity of a stored entity ({dto.Id}) or one preset for an insert " +
                $"({dto.PresetId}), never both.", nameof(dto));

            if (null != dto.Id)
            {
                MarkOld(dto.Id);
                if (dto.IsDirty) MarkDirty(true);
            }
            else if (null != dto.PresetId)
            {
                SetId(dto.PresetId);
            }
        }

        /// <summary>
        /// Creates a new domain entity based on another one ("copy as new"; see
        /// <see cref="DomainEntity{T}(T)"/>).
        /// </summary>
        /// <param name="source">a domain entity to copy</param>
        protected DomainEntity(T source) : base(source) { }


        /// <inheritdoc />
        public abstract TDto ToDto();
    }
}
