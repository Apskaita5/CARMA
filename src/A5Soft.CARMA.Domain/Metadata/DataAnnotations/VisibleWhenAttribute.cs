using System;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Makes the visibility of a property depend on a bool property of the same entity: visible when it is true (or
    /// false if <see cref="Inversed"/>).
    /// </summary>
    /// <remarks>
    /// <para>The condition lives in the domain as a calculated bool property, cached and notifying on change as any
    /// calculated property, so a GUI reevaluates the visibility when it changes
    /// (<see cref="IPropertyMetadata.VisibilityDependsOn"/>). Visibility is independent of a rule's enabled state: a
    /// rule may be disabled for a visible property and vice versa, so each declares its own condition.</para>
    /// <para>Conventions (checked when the metadata is built and by <see cref="Conventions.DomainConventions"/>): the
    /// property named is an instance property of the entity (public or not), of type bool, and not the property
    /// itself.</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class VisibleWhenAttribute : Attribute
    {
        /// <summary>
        /// Declares a visibility condition.
        /// </summary>
        /// <param name="conditionProperty">the name of a bool property of the entity (use nameof)</param>
        public VisibleWhenAttribute(string conditionProperty)
        {
            if (conditionProperty.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(conditionProperty));
            ConditionProperty = conditionProperty.Trim();
        }


        /// <summary>
        /// Gets the name of the bool property the visibility depends on.
        /// </summary>
        public string ConditionProperty { get; }

        /// <summary>
        /// Gets or sets whether the property is visible when the condition is false.
        /// </summary>
        public bool Inversed { get; set; }
    }
}
