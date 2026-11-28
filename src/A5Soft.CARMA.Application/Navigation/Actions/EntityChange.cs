using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Domain;
using System;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// A change of an entity in the scope (<see cref="IChangeHub"/>): published by the <see cref="IActionExecutor"/>
    /// after an action, and by the app's own forms after they save: Created after a create form saves, Updated (with
    /// the updated entity, so rows are remade without fetching: <see cref="RowBuilder{TRow}.From{TEntity}"/>) after an
    /// edit form saves.
    /// </summary>
    public sealed class EntityChange
    {
        /// <summary>
        /// Creates a change, e.g. for an app form to publish after it saved.
        /// </summary>
        /// <param name="id">the entity's identity</param>
        /// <param name="kind">how the entity changed</param>
        /// <param name="origin">the form that made the change, which skips it (it is up to date); null for none</param>
        /// <param name="entity">the entity as saved (an Updated or Created change), for rows to be remade from it; null
        /// for none</param>
        /// <exception cref="ArgumentException">the entity is not of the identity's entity type</exception>
        public EntityChange(IDomainEntityReference id, EntityChangeKind kind, object origin = null, object entity = null)
            : this(id, kind, origin, null, null, entity) { }

        internal EntityChange(IDomainEntityReference id, EntityChangeKind kind, object origin, ActionDeclaration action,
            object result, object entity)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            if (null != entity && !id.DomainEntityType.IsInstanceOfType(entity)) throw new ArgumentException(
                $"A {entity.GetType().Name} is not a {id.DomainEntityType.Name}.", nameof(entity));

            Kind = kind;
            Origin = origin;
            Action = action;
            Result = result;
            Entity = entity;
        }


        /// <summary>Gets the entity type.</summary>
        public Type EntityType => Id.DomainEntityType;

        /// <summary>Gets the entity's identity.</summary>
        public IDomainEntityReference Id { get; }

        /// <summary>Gets how the entity changed.</summary>
        public EntityChangeKind Kind { get; }

        /// <summary>
        /// Gets the form that made the change and is up to date already: it skips the change, instead of reloading
        /// itself; null for none. Lists skip nothing: every list, the one an action ran from included, applies every
        /// change (<see cref="ActionCatalog.GetRowChange"/>).
        /// </summary>
        public object Origin { get; }

        /// <summary>Gets the action that made the change; null if it came from elsewhere.</summary>
        public ActionDeclaration Action { get; }

        /// <summary>Gets the use case result of the action; null for none.</summary>
        public object Result { get; }

        /// <summary>Gets the entity as saved, for rows to be remade from it; null for none.</summary>
        public object Entity { get; }


        /// <summary>Gets whether the change is of an entity.</summary>
        /// <param name="id">the entity's identity</param>
        public bool Concerns(IDomainEntityReference id) => EntityReferences.Same(Id, id);


        /// <inheritdoc />
        public override string ToString() => $"{Kind} {EntityType.Name} {Id.DomainEntityKey}";
    }
}
