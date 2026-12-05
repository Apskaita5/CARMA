using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Reflection
{
    /// <summary>
    /// Reflection over domain types (extension methods of <see cref="Type"/>), for the framework and the rules that
    /// check apps: what a type is (a domain object, an entity, a child list, a DTO, a lookup, a query result) and which
    /// of its fields hold its stored state.
    /// </summary>
    public static class DomainTypes
    {
        private static readonly Assembly FrameworkAssembly = typeof(DomainObject<>).Assembly;
        private static readonly ConcurrentDictionary<Type, Type> LookupEntityTypes =
            new ConcurrentDictionary<Type, Type>();
        private static readonly ConcurrentDictionary<Type, IReadOnlyList<Type>> ChildEntityTypes =
            new ConcurrentDictionary<Type, IReadOnlyList<Type>>();


        /// <summary>
        /// Gets whether a type is a domain object (derives from <see cref="DomainObject{T}"/>, entities included).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsDomainObject(this Type type) => null != type.GetDomainObjectArgument();

        /// <summary>
        /// Gets the type argument a domain object derives <see cref="DomainObject{T}"/> with (which is the type itself
        /// for a concrete one); null if the type is not a domain object.
        /// </summary>
        /// <param name="type">the type</param>
        public static Type GetDomainObjectArgument(this Type type)
            => type.FindGenericBase(typeof(DomainObject<>))?.GetGenericArguments()[0];

        /// <summary>
        /// Gets the type argument a domain entity derives <see cref="DomainEntity{T}"/> with; null if the type is not a
        /// domain entity.
        /// </summary>
        /// <param name="type">the type</param>
        public static Type GetDomainEntityArgument(this Type type)
            => type.FindGenericBase(typeof(DomainEntity<>))?.GetGenericArguments()[0];

        /// <summary>
        /// Gets whether a type has the behaviour of a domain object (state tracking, binding, or a DTO it crosses a
        /// boundary as: <see cref="ITrackState"/>, <see cref="BindableBase"/>, <see cref="IDtoSerializable{TDto}"/>),
        /// so that it is never serialized itself; lookups are values, not domain objects.
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsDomainObjectLike(this Type type)
            => null != type && (typeof(ITrackState).IsAssignableFrom(type) || typeof(BindableBase).IsAssignableFrom(type)
                || null != type.FindGenericInterface(typeof(IDtoSerializable<>)));

        /// <summary>
        /// Gets the DTO type of a domain object (<see cref="DomainObject{T, TDto}"/>,
        /// <see cref="DomainEntity{T, TDto}"/>); null if it has none.
        /// </summary>
        /// <param name="type">the type</param>
        public static Type GetDtoType(this Type type)
            => (type.FindGenericBase(typeof(DomainEntity<,>)) ?? type.FindGenericBase(typeof(DomainObject<,>)))
                ?.GetGenericArguments()[1];

        /// <summary>
        /// Gets whether a type is a DTO of a domain object (<see cref="IDomainObjectDto"/>).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsDto(this Type type) => null != type && typeof(IDomainObjectDto).IsAssignableFrom(type);

        /// <summary>
        /// Gets whether a type is a list of child domain objects (derives from <see cref="DomainBindingList{TChild}"/>).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsChildList(this Type type) => null != type.GetChildListItemType();

        /// <summary>
        /// Gets the type of the children of a child list (<see cref="DomainBindingList{TChild}"/>); null if the type is
        /// not a child list.
        /// </summary>
        /// <param name="type">the type</param>
        public static Type GetChildListItemType(this Type type)
            => type.FindGenericBase(typeof(DomainBindingList<>))?.GetGenericArguments()[0];

        /// <summary>
        /// Gets whether a type is a lookup (implements, or is, <see cref="ILookup{T}"/>).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsLookup(this Type type) => null != type.GetLookupEntityType();

        /// <summary>
        /// Gets the type of the entity a lookup references (the T of its <see cref="ILookup{T}"/>); null if the type is
        /// not a lookup.
        /// </summary>
        /// <param name="type">the type</param>
        public static Type GetLookupEntityType(this Type type)
            => null == type ? null : LookupEntityTypes.GetOrAdd(type,
                t => t.FindGenericInterface(typeof(ILookup<>))?.GetGenericArguments()[0]);

        /// <summary>
        /// Gets whether a type is a query result or a query result item (<see cref="QueryResultBase"/>).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsQueryResult(this Type type)
            => null != type && typeof(QueryResultBase).IsAssignableFrom(type);

        /// <summary>
        /// Gets the domain singleton a singleton lookup views: TSingleton of <see cref="SingletonLookupBase{TSingleton}"/>;
        /// null for any other type.
        /// </summary>
        /// <param name="type">the type</param>
        public static Type GetSingletonLookupSingletonType(this Type type)
            => type?.FindGenericBase(typeof(SingletonLookupBase<>))?.GetGenericArguments()[0];

        /// <summary>
        /// Gets whether a type is a singleton lookup (derives from <see cref="SingletonLookupBase{TSingleton}"/>).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsSingletonLookup(this Type type) => null != type.GetSingletonLookupSingletonType();

        /// <summary>
        /// Gets whether a type holds domain state: a domain object, a DTO, a lookup or a query result.
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsDomainStateType(this Type type)
            => type.IsDomainObject() || type.IsDto() || type.IsLookup() || type.IsQueryResult();

        /// <summary>
        /// Gets whether a type is trackable as a child: a stateful object (<see cref="ITrackState"/>) or one that
        /// notifies of its changes (<see cref="INotifyPropertyChanged"/>, <see cref="IBindingList"/>,
        /// <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsTrackable(this Type type)
            => null != type && (typeof(ITrackState).IsAssignableFrom(type)
                || typeof(INotifyPropertyChanged).IsAssignableFrom(type) || typeof(IBindingList).IsAssignableFrom(type)
                || typeof(System.Collections.Specialized.INotifyCollectionChanged).IsAssignableFrom(type));

        /// <summary>
        /// Gets the fields of a domain object that hold its stored state: every instance field declared by the type and
        /// its base classes outside the framework, except those marked <see cref="NotStoredAttribute"/> and delegates
        /// (event handlers).
        /// </summary>
        /// <param name="type">a domain object type</param>
        public static IReadOnlyList<FieldInfo> GetStoredFields(this Type type)
        {
            if (null == type) throw new ArgumentNullException(nameof(type));

            return type.GetFieldsInHierarchy(IsFrameworkType)
                .Where(f => !f.IsDefined(typeof(NotStoredAttribute), false)
                    && !typeof(Delegate).IsAssignableFrom(f.FieldType))
                .ToList();
        }

        /// <summary>
        /// Gets the field marked [ChildField] for a property, in a domain object type or its base classes outside the
        /// framework; null if there is none.
        /// </summary>
        /// <param name="type">a domain object type</param>
        /// <param name="propertyName">the property's name</param>
        public static FieldInfo FindChildField(this Type type, string propertyName)
            => type?.GetFieldsInHierarchy(IsFrameworkType)
                .FirstOrDefault(f => f.GetCustomAttribute<ChildFieldAttribute>()?.PropertyName == propertyName);

        /// <summary>
        /// Gets the child entity types of a domain object at any depth: the entities its [ChildField] fields hold (a
        /// child object, or the items of a child list), their children, and so on, through child objects that are not
        /// entities too. A change to the object changes them, so the lookups of them depend on it.
        /// </summary>
        /// <param name="type">a domain object type (any other type has none)</param>
        /// <returns>the child entity types, each once; empty for none</returns>
        /// <remarks>Each type found is the declared type of a child field or of a child list's items only, not its
        /// subclasses: a lookup over a subclass child (e.g. a cash payment in a list of payments) is not dropped with
        /// the parent (drop it in the use case's InvalidateClientCache override, or turn its caching off:
        /// <see cref="ClientCacheLifetimeAttribute"/>).</remarks>
        public static IReadOnlyList<Type> GetChildEntityTypes(this Type type)
        {
            if (null == type) throw new ArgumentNullException(nameof(type));

            return ChildEntityTypes.GetOrAdd(type, t =>
            {
                var result = new List<Type>();
                var visited = new HashSet<Type> { t };
                var pending = new Queue<Type>();
                pending.Enqueue(t);

                while (pending.Count > 0)
                {
                    foreach (var field in pending.Dequeue().GetFieldsInHierarchy(IsFrameworkType)
                        .Where(f => f.IsDefined(typeof(ChildFieldAttribute), false)))
                    {
                        var child = field.FieldType.GetChildListItemType() ?? field.FieldType;
                        if (!child.IsDomainObject() || !visited.Add(child)) continue;

                        if (null != child.GetDomainEntityArgument()) result.Add(child);
                        pending.Enqueue(child);
                    }
                }

                return result.AsReadOnly();
            });
        }

        /// <summary>
        /// Gets whether a type is declared by the framework itself (A5Soft.CARMA.Domain).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsFrameworkType(this Type type) => null != type && type.Assembly == FrameworkAssembly;
    }
}
