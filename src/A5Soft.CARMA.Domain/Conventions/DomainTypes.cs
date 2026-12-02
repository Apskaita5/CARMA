using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// Reflection over domain types for the convention rules: what a type is (a domain object, its DTO, a lookup, a
    /// query result) and which of its fields hold its stored state.
    /// </summary>
    public static class DomainTypes
    {
        private static readonly Assembly FrameworkAssembly = typeof(DomainObject<>).Assembly;


        /// <summary>
        /// Gets whether a type is a domain object (derives from <see cref="DomainObject{T}"/>).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsDomainObject(Type type) => null != GetDomainObjectArgument(type);

        /// <summary>
        /// Gets the type argument a domain object derives <see cref="DomainObject{T}"/> with (which is the type itself
        /// for a concrete one); null if the type is not a domain object.
        /// </summary>
        /// <param name="type">the type</param>
        public static Type GetDomainObjectArgument(Type type)
            => FindGenericBase(type, typeof(DomainObject<>))?.GetGenericArguments()[0];

        /// <summary>
        /// Gets the DTO type of a domain object (<see cref="DomainObject{T, TDto}"/>,
        /// <see cref="DomainEntity{T, TDto}"/>); null if it has none.
        /// </summary>
        /// <param name="type">the type</param>
        public static Type GetDtoType(Type type)
            => (FindGenericBase(type, typeof(DomainEntity<,>)) ?? FindGenericBase(type, typeof(DomainObject<,>)))
                ?.GetGenericArguments()[1];

        /// <summary>
        /// Gets whether a type is a DTO of a domain object (<see cref="IDomainObjectDto"/>).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsDto(Type type) => null != type && typeof(IDomainObjectDto).IsAssignableFrom(type);

        /// <summary>
        /// Gets whether a type is a lookup (<see cref="ILookup{T}"/>).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsLookup(Type type) => null != type && type.GetInterfaces()
            .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ILookup<>));

        /// <summary>
        /// Gets whether a type is a query result or a query result item (<see cref="QueryResultBase"/>).
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsQueryResult(Type type) => null != type && typeof(QueryResultBase).IsAssignableFrom(type);

        /// <summary>
        /// Gets whether a type holds domain state: a domain object, a DTO, a lookup or a query result.
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsDomainStateType(Type type)
            => IsDomainObject(type) || IsDto(type) || IsLookup(type) || IsQueryResult(type);

        /// <summary>
        /// Gets the fields of a domain object that hold its stored state: every instance field declared by the type and
        /// its base classes outside the framework, except those marked <see cref="NotStoredAttribute"/> and delegates
        /// (event handlers).
        /// </summary>
        /// <param name="type">a domain object type</param>
        public static IReadOnlyList<FieldInfo> GetStoredFields(Type type)
        {
            if (null == type) throw new ArgumentNullException(nameof(type));

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                | BindingFlags.DeclaredOnly;

            var result = new List<FieldInfo>();
            for (var current = type; null != current && current != typeof(object)
                && current.Assembly != FrameworkAssembly; current = current.BaseType)
            {
                result.AddRange(current.GetFields(flags).Where(f => !f.IsDefined(typeof(NotStoredAttribute), false)
                    && !typeof(Delegate).IsAssignableFrom(f.FieldType)));
            }
            return result;
        }

        /// <summary>
        /// Gets whether a type is declared by the framework itself.
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsFrameworkType(Type type) => null != type && type.Assembly == FrameworkAssembly;


        private static Type FindGenericBase(Type type, Type genericDefinition)
        {
            for (var current = type; null != current && current != typeof(object); current = current.BaseType)
            {
                if (current.IsGenericType && current.GetGenericTypeDefinition() == genericDefinition) return current;
            }
            return null;
        }
    }
}
