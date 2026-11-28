using A5Soft.CARMA.Domain;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Linq.Expressions;

namespace A5Soft.CARMA.Application.Navigation.Actions.Model
{
    /// <summary>
    /// The entity behind a row (<see cref="EntityQueryResultItemBase{T}"/>), a details view
    /// (<see cref="EntityQueryResultBase{T}"/>) or a loaded entity (<see cref="IDomainEntity{T}"/>), and the
    /// description of a target.
    /// </summary>
    internal static class EntityReferences
    {
        private static readonly ConcurrentDictionary<Type, (Type EntityType, Func<object, IDomainEntityReference> Id)> Rows
            = new ConcurrentDictionary<Type, (Type, Func<object, IDomainEntityReference>)>();
        private static readonly ConcurrentDictionary<Type, (Type EntityType, Func<object, IDomainEntityReference> Id)> References
            = new ConcurrentDictionary<Type, (Type, Func<object, IDomainEntityReference>)>();
        private static readonly ConcurrentDictionary<Type, bool> OwnToString = new ConcurrentDictionary<Type, bool>();


        /// <summary>Gets the entity type of a row type; null if it is not an entity's row.</summary>
        internal static Type RowEntityType(Type rowType) => Rows.GetOrAdd(rowType, ForRow).EntityType;

        /// <summary>Gets the identity of the entity behind a row; null if none.</summary>
        internal static IDomainEntityReference RowIdentity(object row)
        {
            if (null == row) return null;
            var (type, id) = Rows.GetOrAdd(row.GetType(), ForRow);
            return null == type ? null : id(row);
        }

        /// <summary>Gets the entity type of a loaded entity or details view type; null if it is neither.</summary>
        internal static Type ReferenceEntityType(Type type) => References.GetOrAdd(type, ForReference).EntityType;

        /// <summary>Gets the entity type and identity of a loaded entity or a details view; null type if it is
        /// neither.</summary>
        internal static (Type EntityType, IDomainEntityReference Id) OfReference(object target)
        {
            if (null == target) return (null, null);
            var (type, id) = References.GetOrAdd(target.GetType(), ForReference);
            return null == type ? (null, null) : (type, id(target));
        }

        /// <summary>Gets whether two references are of the same entity.</summary>
        internal static bool Same(IDomainEntityReference first, IDomainEntityReference second)
            => null != first && null != second && first.DomainEntityType == second.DomainEntityType
            && string.Equals(first.DomainEntityKey, second.DomainEntityKey, StringComparison.Ordinal);

        /// <summary>Gets whether a type overrides <see cref="object.ToString"/>, itself or through a base.</summary>
        internal static bool HasOwnToString(Type type) => OwnToString.GetOrAdd(type,
            t => t.GetMethod(nameof(ToString), Type.EmptyTypes)?.DeclaringType != typeof(object));

        internal static string Describe(object target)
        {
            if (null == target) return null;
            EnsureDescribable(target.GetType());
            return target.ToString();
        }

        /// <summary>
        /// Checks that a target type describes itself, before its description is needed.
        /// </summary>
        /// <exception cref="InvalidOperationException">the type does not override <see cref="object.ToString"/></exception>
        internal static void EnsureDescribable(Type type)
        {
            if (!HasOwnToString(type)) throw new InvalidOperationException(
                $"{type.FullName} does not override ToString(): an action target describes itself with a " +
                "short localized description of its entity (a convention checked by CarmaConventions).");
        }


        private static (Type, Func<object, IDomainEntityReference>) ForRow(Type rowType)
        {
            var closed = FindBase(rowType, typeof(EntityQueryResultItemBase<>));
            return null == closed ? (null, null)
                : (closed.GetGenericArguments()[0], Getter(closed, nameof(EntityQueryResultItemBase<object>.Id)));
        }

        private static (Type, Func<object, IDomainEntityReference>) ForReference(Type type)
        {
            var contract = type.GetInterfaces().FirstOrDefault(i => i.IsGenericType
                && i.GetGenericTypeDefinition() == typeof(IDomainEntity<>));
            if (null != contract)
                return (contract.GetGenericArguments()[0], Getter(contract, nameof(IDomainEntity<object>.Id)));

            var view = FindBase(type, typeof(EntityQueryResultBase<>));
            return null == view ? (null, null)
                : (view.GetGenericArguments()[0], Getter(view, nameof(EntityQueryResultBase<object>.Id)));
        }

        private static Type FindBase(Type type, Type genericDefinition)
        {
            for (var current = type; null != current && current != typeof(object); current = current.BaseType)
                if (current.IsGenericType && current.GetGenericTypeDefinition() == genericDefinition) return current;
            return null;
        }

        private static Func<object, IDomainEntityReference> Getter(Type declaringType, string property)
        {
            var source = Expression.Parameter(typeof(object), "source");
            var body = Expression.TypeAs(Expression.Property(Expression.Convert(source, declaringType), property),
                typeof(IDomainEntityReference));
            return Expression.Lambda<Func<object, IDomainEntityReference>>(body, source).Compile();
        }
    }
}
