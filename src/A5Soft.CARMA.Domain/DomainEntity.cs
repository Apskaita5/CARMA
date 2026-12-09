using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using System;
using System.ComponentModel;
using System.Diagnostics;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// A base class for all domain entities that have an identity (i.e. more than one entity
    /// of the type exists in the domain) yet have no wire transfer and auditing functionality.
    /// </summary>
    /// <typeparam name="T">a type of the domain entity implementation</typeparam>
    /// <remarks>Domain entities cannot contain new-hidden properties or methods</remarks>
    public abstract class DomainEntity<T> : DomainObject<T>, IDomainEntity<T>
        where T : DomainEntity<T>
    {
        #region Constructors

        /// <summary>
        /// Creates a new instance of the object.
        /// </summary>
        [DebuggerHidden]
        [DebuggerStepThrough]
        protected DomainEntity(IDomainContext context)
            : base(context) {}

        /// <summary>
        /// Creates an instance of an existing (stored) entity; or, if allowed, a new one when no identity is given.
        /// </summary>
        /// <param name="identity">the identity of the existing entity; null for a new entity, if allowed</param>
        /// <param name="context">an app execution context</param>
        /// <param name="allowNewIdentity">whether a null identity creates a new entity rather than throwing</param>
        /// <remarks>To create a new entity with a preset identity, create a new one and call <see cref="SetId"/>.</remarks>
        [DebuggerHidden]
        [DebuggerStepThrough]
        protected DomainEntity(DomainEntityIdentity<T> identity, IDomainContext context,
            bool allowNewIdentity = false) : base(context)
        {
            if (!allowNewIdentity && null == identity)
            {
                throw new InvalidOperationException("Cannot set new (null) identity for an existing entity.");
            }

            if (null != identity) MarkOld(identity);
        }

        /// <summary>
        /// Creates a new entity based on another one ("copy as new", e.g. copy an invoice): a new instance without an
        /// identity, dirty, not deleted and not a child, whatever the state of the entity copied.
        /// </summary>
        /// <param name="entityToCopy">an entity to copy</param>
        /// <remarks>A derived copy constructor copies only what the new instance can safely reuse (never the identity,
        /// audit data or state), copies its child lists as new children, and calls
        /// <see cref="DomainObject{T}.RegisterCurrentChildValues"/> after assigning its child fields.</remarks>
        [DebuggerHidden]
        [DebuggerStepThrough]
        protected DomainEntity(T entityToCopy) : base(entityToCopy)
        { }

        #endregion

        #region Properties

        private bool _isNew = true;


        /// <summary>
        /// An id of the domain entity: of the stored entity; for a new entity, null, or the identity preset for its
        /// insert (<see cref="SetId"/>).
        /// </summary>
        [Browsable(true)]
        public DomainEntityIdentity<T> Id { get; private set; } = null;

        /// <summary>
        /// Returns true if this is a new object, false if it is a pre-existing object.
        /// </summary>
        /// <remarks>
        /// An object is considered to be new if its data have not yet been saved to the database (or have been
        /// deleted from it), whether or not its identity is preset (<see cref="SetId"/>). It is set by the state
        /// methods only: new on creation and by <see cref="MarkNew"/>, existing by <see cref="MarkOld"/>.
        /// </remarks>
        /// <returns>A value indicating if this object is new.</returns>
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public bool IsNew => _isNew;

        /// <summary>
        /// Gets whether an identity can be preset for the insert of a new entity of this type
        /// (<see cref="SetId"/>); false by default. Override it to return true for a type whose identities are
        /// meant to be chosen outside the database, e.g. kept by an ETL chain.
        /// </summary>
        /// <remarks>Read in the base constructors (when an entity is rebuilt from a DTO with a preset identity): the
        /// override returns a constant and never reads an instance field, which is not assigned yet.</remarks>
        protected virtual bool AllowPresetIdentity => false;

        /// <inheritdoc cref="ITrackState.IsSavable" />
        public override bool IsSavable => IsDeleted ? !_isNew : IsDirty && IsValid;   // a deletion stores no data to validate

        #endregion

        /// <summary>
        /// Marks the object as being a new object. This also marks the object
        /// as being dirty and ensures that it is not marked for deletion.
        /// </summary>
        /// <remarks>
        /// If you override this method, make sure to call the base
        /// implementation after executing your new code.
        /// </remarks>
        protected override void MarkNew()
        {
            Id = null;
            _isNew = true;
            base.MarkNew();
        }

        /// <summary>
        /// Presets the identity of a new entity, for its insert: the repository stores the entity under it rather
        /// than generating one (e.g. to keep the identity of a record imported by an ETL chain). The entity stays new.
        /// </summary>
        /// <param name="identity">the identity to insert the entity under</param>
        /// <exception cref="ArgumentNullException">the identity is null</exception>
        /// <exception cref="InvalidOperationException">the entity type does not allow preset identities
        /// (<see cref="AllowPresetIdentity"/>); or the entity is not new: an existing entity's identity never changes</exception>
        /// <remarks>
        /// <para><b>The framework checks nothing of the key</b> but its form. Its danger is with the app: an identity
        /// taken from outside (a client, a file) chooses the row inserted, so</para>
        /// <list type="bullet">
        /// <item>the repository must insert a new entity under its preset identity, never upsert it: an identity that
        /// exists already must fail, not overwrite a row (possibly of another user or tenant);</item>
        /// <item>a key taken from outside must be unguessable (e.g. a GUID), or validated as the app's own, so that
        /// it cannot be chosen to collide with another record on purpose;</item>
        /// <item>an update never takes an identity from a client: a use case fetches the trusted entity by its
        /// identity, authorizes it and merges the client's data into it.</item>
        /// </list>
        /// <para>A preset identity crosses a boundary as the DTO's <c>PresetId</c>, never as its <c>Id</c>, which only
        /// a stored entity has. A type allows preset identities only if it says so (<see cref="AllowPresetIdentity"/>),
        /// so that a client cannot preset the identity of an ordinary entity.</para>
        /// </remarks>
        protected void SetId(DomainEntityIdentity<T> identity)
        {
            if (null == identity) throw new ArgumentNullException(nameof(identity));
            if (!AllowPresetIdentity) throw new InvalidOperationException(
                $"Entity type {typeof(T).FullName} does not allow a preset identity ({identity}): override " +
                $"{nameof(AllowPresetIdentity)} for a type whose identities are chosen outside the database.");
            if (!_isNew) throw new InvalidOperationException(
                $"The identity of an existing entity ({Id}) cannot be changed: only a new entity's can be preset.");

            if (Id == identity) return;

            Id = identity;
            OnPropertyChanged(nameof(Id));
        }

        /// <summary>
        /// Marks the object as being an old (not new) object. This also
        /// marks the object as being unchanged (not dirty).
        /// </summary>
        /// <remarks>
        /// <para>
        /// You should call this method in the implementation of
        /// DataPortal_Fetch to indicate that an existing object has been
        /// successfully retrieved from the database.
        /// </para><para>
        /// You should call this method in the implementation of
        /// DataPortal_Update to indicate that a new object has been successfully
        /// inserted into the database.
        /// </para><para>
        /// If you override this method, make sure to call the base
        /// implementation after executing your new code.
        /// </para>
        /// </remarks>
        protected virtual void MarkOld(DomainEntityIdentity<T> identity)
        {
            identity.EnsureValidIdentityFor<T>();
            Id = identity;
            _isNew = false;
            MarkClean();
        }
    }
}
