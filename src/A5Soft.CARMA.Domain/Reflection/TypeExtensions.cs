using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace A5Soft.CARMA.Domain.Reflection
{
    /// <summary>
    /// Reflection over types, for the framework and the rules that check apps: generic bases and interfaces, tasks,
    /// collections, nullable and immutable types, and the members of a type's hierarchy.
    /// </summary>
    public static class TypeExtensions
    {
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly HashSet<Type> ImmutableTypes = new HashSet<Type>
        {
            typeof(string), typeof(decimal), typeof(DateTime), typeof(DateTimeOffset), typeof(TimeSpan), typeof(Guid),
            typeof(Type)
        };
        private static readonly HashSet<Type> ReadOnlyInterfaces = new HashSet<Type>
        {
            typeof(IEnumerable<>), typeof(IReadOnlyCollection<>), typeof(IReadOnlyList<>), typeof(IReadOnlyDictionary<,>)
        };


        /// <summary>
        /// Gets whether a type is a closed (or open) type of a generic definition, e.g. <c>Task&lt;int&gt;</c> of
        /// <c>Task&lt;&gt;</c>.
        /// </summary>
        /// <param name="type">the type</param>
        /// <param name="genericDefinition">the generic type definition</param>
        public static bool IsGenericTypeOf(this Type type, Type genericDefinition)
            => null != type && type.IsGenericType && type.GetGenericTypeDefinition() == genericDefinition;

        /// <summary>
        /// Finds the type, or the first of its base types, that is of a generic class definition, e.g.
        /// <c>DomainObject&lt;Invoice&gt;</c> for <c>DomainObject&lt;&gt;</c>; null if there is none.
        /// </summary>
        /// <param name="type">the type</param>
        /// <param name="genericDefinition">the generic class definition</param>
        public static Type FindGenericBase(this Type type, Type genericDefinition)
        {
            for (var current = type; null != current && current != typeof(object); current = current.BaseType)
                if (current.IsGenericTypeOf(genericDefinition)) return current;
            return null;
        }

        /// <summary>
        /// Gets whether a type is, or derives from, a type of a generic class definition.
        /// </summary>
        /// <param name="type">the type</param>
        /// <param name="genericDefinition">the generic class definition</param>
        public static bool DerivesFromGeneric(this Type type, Type genericDefinition)
            => null != type.FindGenericBase(genericDefinition);

        /// <summary>
        /// Finds the interface of a generic definition that a type implements (or is, if it is an interface itself),
        /// e.g. <c>ILookup&lt;Customer&gt;</c> for <c>ILookup&lt;&gt;</c>; null if there is none, the first one if there
        /// are several.
        /// </summary>
        /// <param name="type">the type</param>
        /// <param name="genericDefinition">the generic interface definition</param>
        public static Type FindGenericInterface(this Type type, Type genericDefinition)
            => type.FindGenericInterfaces(genericDefinition).FirstOrDefault();

        /// <summary>
        /// Finds every interface of a generic definition that a type implements (or is, if it is an interface itself).
        /// </summary>
        /// <param name="type">the type</param>
        /// <param name="genericDefinition">the generic interface definition</param>
        public static IReadOnlyList<Type> FindGenericInterfaces(this Type type, Type genericDefinition)
        {
            if (null == type) return Array.Empty<Type>();
            return (type.IsInterface ? new[] { type } : Array.Empty<Type>())
                .Concat(type.GetInterfaces())
                .Where(i => i.IsGenericTypeOf(genericDefinition))
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// Gets whether a type is <see cref="Task"/> or <see cref="Task{TResult}"/>.
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsTask(this Type type) => type == typeof(Task) || type.IsGenericTypeOf(typeof(Task<>));

        /// <summary>
        /// Gets the result type of a <see cref="Task{TResult}"/>; null for a <see cref="Task"/> or any other type.
        /// </summary>
        /// <param name="type">the type</param>
        public static Type GetTaskResultType(this Type type)
            => type.IsGenericTypeOf(typeof(Task<>)) ? type.GetGenericArguments()[0] : null;

        /// <summary>
        /// Gets the element type of a generic collection (an <see cref="IEnumerable{T}"/>, string excluded); null if the
        /// type is none.
        /// </summary>
        /// <param name="type">the type</param>
        public static Type GetCollectionElementType(this Type type)
        {
            if (null == type || type == typeof(string)) return null;
            if (type.IsArray) return type.GetElementType();
            return type.FindGenericInterface(typeof(IEnumerable<>))?.GetGenericArguments()[0];
        }

        /// <summary>
        /// Gets the underlying type of a nullable value type, or the type itself if it is not one.
        /// </summary>
        /// <param name="type">the type</param>
        public static Type UnwrapNullable(this Type type)
            => null == type ? null : Nullable.GetUnderlyingType(type) ?? type;

        /// <summary>
        /// Gets whether a type's instances are immutable, so that one can be shared safely: a primitive, string,
        /// decimal, date and time, <see cref="Guid"/>, <see cref="Type"/>, an enum, a delegate, a
        /// <see cref="DomainEntityIdentity{T}"/>, a nullable of such, an immutable collection
        /// (System.Collections.Immutable) or a read-only collection interface of such.
        /// </summary>
        /// <param name="type">the type</param>
        public static bool IsImmutable(this Type type)
        {
            if (null == type) return false;
            if (type.IsPrimitive || type.IsEnum || ImmutableTypes.Contains(type)) return true;
            if (typeof(Delegate).IsAssignableFrom(type)) return true;
            if (!type.IsGenericType) return false;

            var definition = type.GetGenericTypeDefinition();
            var arguments = type.GetGenericArguments();
            if (definition == typeof(DomainEntityIdentity<>)) return true;
            if (definition == typeof(Nullable<>)) return arguments[0].IsImmutable();
            if (ReadOnlyInterfaces.Contains(definition) || definition.Namespace == "System.Collections.Immutable")
                return arguments.All(IsImmutable);

            return false;
        }

        /// <summary>
        /// Gets the enum info of an enum type (<see cref="EnumInfo.Get"/>).
        /// </summary>
        /// <param name="enumType">an enum type</param>
        /// <exception cref="ArgumentNullException">the type is null</exception>
        /// <exception cref="ArgumentException">the type is not an enum</exception>
        public static EnumInfo GetEnumInfo(this Type enumType) => EnumInfo.Get(enumType);

        /// <summary>
        /// Gets a type and its base types, most derived first, <see cref="object"/> excluded.
        /// </summary>
        /// <param name="type">the type</param>
        /// <param name="until">where to stop: the first type it is true for is not included, nor its bases; null for
        /// none</param>
        public static IEnumerable<Type> GetTypeHierarchy(this Type type, Func<Type, bool> until = null)
        {
            for (var current = type; null != current && current != typeof(object)
                && (null == until || !until(current)); current = current.BaseType)
                yield return current;
        }

        /// <summary>
        /// Gets the fields declared by a type and its base types (each type's own, so that the private fields of the
        /// bases are included), most derived first.
        /// </summary>
        /// <param name="type">the type</param>
        /// <param name="until">where to stop (<see cref="GetTypeHierarchy"/>); null for none</param>
        /// <param name="flags">the fields to get; instance fields of any visibility by default</param>
        public static IEnumerable<FieldInfo> GetFieldsInHierarchy(this Type type, Func<Type, bool> until = null,
            BindingFlags flags = AnyInstance)
            => type.GetTypeHierarchy(until).SelectMany(t => t.GetFields(flags | BindingFlags.DeclaredOnly));

        /// <summary>
        /// Gets the properties declared by a type and its base types (each type's own, so that the private ones of the
        /// bases are included), most derived first.
        /// </summary>
        /// <param name="type">the type</param>
        /// <param name="until">where to stop (<see cref="GetTypeHierarchy"/>); null for none</param>
        /// <param name="flags">the properties to get; instance properties of any visibility by default</param>
        public static IEnumerable<PropertyInfo> GetPropertiesInHierarchy(this Type type, Func<Type, bool> until = null,
            BindingFlags flags = AnyInstance)
            => type.GetTypeHierarchy(until).SelectMany(t => t.GetProperties(flags | BindingFlags.DeclaredOnly));

        /// <summary>
        /// Finds an instance property (not an indexer) of any visibility by its name: the most derived one in the type's
        /// hierarchy, or, for an interface, in the interfaces it extends; null if there is none.
        /// </summary>
        /// <param name="type">the type</param>
        /// <param name="name">the property's name</param>
        public static PropertyInfo FindProperty(this Type type, string name)
        {
            if (null == type || string.IsNullOrEmpty(name)) return null;

            var found = type.GetPropertiesInHierarchy()
                .FirstOrDefault(p => p.Name == name && p.GetIndexParameters().Length < 1);
            if (null != found || !type.IsInterface) return found;

            return type.GetInterfaces().Select(i => i.GetProperty(name))
                .FirstOrDefault(p => null != p && p.GetIndexParameters().Length < 1);
        }
    }
}
