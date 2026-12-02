using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace A5Soft.CARMA.Domain.ChildrenManager
{
    /// <summary>
    /// Defines a generic class storing information related to child fields of type TClass.
    /// </summary>
    internal sealed class ChildrenInfo<TClass>
        where TClass : DomainObject<TClass>
    {
        /// <summary>
        /// The default constructor for the ChildrenInfo class. It initializes a list of ChildFieldInfo objects: the
        /// fields marked <see cref="ChildFieldAttribute"/> of TClass and of its base classes.
        /// </summary>
        /// <exception cref="InvalidOperationException">a field marked is of a value type, or two fields marked have
        /// the same name</exception>
        public ChildrenInfo()
        {
            var result = new List<ChildFieldInfo<TClass>>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            var properties = new HashSet<string>(StringComparer.Ordinal);

            // the whole hierarchy, each type's own fields: a private field of a base class is not returned for TClass
            foreach (var field in typeof(TClass).GetFieldsInHierarchy())
            {
                var attribute = field.GetCustomAttribute<ChildFieldAttribute>();
                if (null == attribute) continue;

                if (field.FieldType.IsValueType) throw new InvalidOperationException(
                    $"Field {field.DeclaringType?.FullName}.{field.Name} is marked [ChildField], but its type " +
                    $"{field.FieldType.FullName} is a value type: a child is an object.");
                if (!names.Add(field.Name)) throw new InvalidOperationException(
                    $"Type {typeof(TClass).FullName} has more than one field named {field.Name} marked " +
                    "[ChildField] (in its base classes): child fields are found by name, so rename one.");

                if (!properties.Add(attribute.PropertyName)) throw new InvalidOperationException(
                    $"Type {typeof(TClass).FullName} has more than one field marked [ChildField(\"" +
                    $"{attribute.PropertyName}\")] (in its base classes): a property has one child field.");

                result.Add(new ChildFieldInfo<TClass>(field, attribute.PropertyName));
            }

            ChildFields = result;
        }

        /// <summary>
        /// Gets the read-only collection of child fields for a class of type TClass.
        /// </summary>
        public IReadOnlyCollection<ChildFieldInfo<TClass>> ChildFields { get; }
    }
}