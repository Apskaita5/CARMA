using System;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// An attribute to mark a child field.
    /// </summary>
    /// <remarks>The field is declared by the child's own type: a domain object, a <see cref="DomainBindingList{TChild}"/>
    /// (or a type deriving from one). The framework tracks the child by the field's declared type: a stateful child
    /// in a field declared by an interface or a base type it implements (e.g. IBindingList, object) is not tracked
    /// as one, so its dirtiness, validity, warnings, rules and binding options do not cascade to the parent. A
    /// constructor that assigns the field directly calls RegisterCurrentChildValues after it (see
    /// <see cref="Conventions.CarmaRules.ChildFields"/>). A child field keeps no deleted child: a stored child in it is
    /// edited in place, and if the app replaces it, the repository deletes the former child (e.g. by the parent's
    /// key).</remarks>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public class ChildFieldAttribute : Attribute
    {
        /// <summary>
        /// A child field attribute.
        /// </summary>
        /// <param name="propertyName">a name of the property that exposes the field</param>
        public ChildFieldAttribute(string propertyName)
        {
            if (string.IsNullOrWhiteSpace(propertyName)) throw new ArgumentNullException(nameof(propertyName));
            PropertyName = propertyName.Trim();
        }

        /// <summary>
        /// a name of the property that exposes the field
        /// </summary>
        public string PropertyName { get; }
    }
}
