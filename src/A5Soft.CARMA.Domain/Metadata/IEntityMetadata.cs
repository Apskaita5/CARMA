using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace A5Soft.CARMA.Domain.Metadata
{
    /// <summary>
    /// Common interface for entity (class) metadata localization provider.
    /// </summary>
    /// <remarks>Entity could be commonly described in:
    /// 1) Web edit form header or winforms/WPF form caption for a new entity instance;
    /// 2) Web edit form header or winforms/WPF form caption for an existing entity instance being edited;
    /// 3) Menu item for a new instance of the entity or a tooltip for a button (in all types of interfaces);
    /// 4) (Contextual) menu item for editing an entity or a tooltip for a button (in all types of interfaces);
    /// 5) (Contextual) menu item for deleting an entity or a tooltip for a button (in all types of interfaces).
    /// Paras 4 and 5 are actually actions (use cases), therefore not a part of entity metadata.
    /// While creating a new instance (para 3) of an entity usually is not a use case
    /// (does not require specific actions except for invoking constructor).
    /// <para>Conventions: a type shown to a user carries <see cref="DataAnnotations.ClassDescriptionAttribute"/> with a
    /// resource key (its assembly declares <see cref="DataAnnotations.DisplayResourcesAttribute"/>); building the
    /// metadata checks the declarations of the type and its properties (<see cref="Conventions.DomainConventions.ValidateType(System.Type)"/>)
    /// and throws if they breach the conventions.</para></remarks>
    public interface IEntityMetadata
    {
        /// <summary>
        /// Gets a type of the entity described.
        /// </summary>
        Type EntityType { get; }

        /// <summary>
        /// Gets a collection of metadata descriptions for entity properties.
        /// </summary>
        ReadOnlyDictionary<string, IPropertyMetadata> Properties { get; }

        /// <summary>
        /// Gets all the property names, ordered by display order (<see cref="IPropertyMetadata.GetDisplayOrder"/>),
        /// then by declaration.
        /// </summary>
        IReadOnlyList<string> PropertyNames { get; }

        /// <summary>
        /// Gets the names of the entity's other instance properties, which have no metadata: those marked
        /// [IgnorePropertyMetadata] and the non-public ones (of any visibility, in the type's hierarchy), explicit
        /// interface implementations also by their short names; ordered by name.
        /// </summary>
        IReadOnlyList<string> IgnoredPropertyNames { get; }

        /// <summary>
        /// Gets a collection of metadata descriptions for entity methods.
        /// </summary>
        ReadOnlyDictionary<string, IMethodMetadata> Methods { get; }

        /// <summary>
        /// Gets how a lookup is displayed in a choice control; null unless the entity type is a lookup
        /// (<see cref="ILookup{T}"/>).
        /// </summary>
        ILookupDisplayMetadata LookupDisplay { get; }


        /// <summary>
        /// Gets a <see cref="IPropertyMetadata"/> instance for the property specified
        /// (null if no metadata for the property).
        /// </summary>
        /// <param name="propertyName">a name of the property to get the metadata for</param>
        /// <returns>a <see cref="IPropertyMetadata"/> instance for the property specified
        /// (null if no metadata for the property)</returns>
        IPropertyMetadata GetPropertyMetadata(string propertyName);

        /// <summary>
        /// Gets whether the entity has an instance property of the name, with metadata (<see cref="PropertyNames"/>) or
        /// without (<see cref="IgnoredPropertyNames"/>).
        /// </summary>
        /// <param name="propertyName">the name of the property</param>
        /// <returns>true if it has one, otherwise false (also for null)</returns>
        bool HasProperty(string propertyName);

        /// <summary>
        /// Gets a localized value that is used for display in the UI
        /// for a new instance of the entity (typically used as a form caption/header).
        /// </summary>
        /// <returns>a localized value that is used for display in the UI</returns>
        string GetDisplayNameForNew();

        /// <summary>
        /// Gets a localized value that is used to display a description in the UI
        /// for an old entity instance (typically used as a form caption/header).
        /// </summary>
        /// <returns>a localized value that is used for display in the UI</returns>
        string GetDisplayNameForOld();

        /// <summary>
        /// Gets an URI for help file and topic for the entity.
        /// </summary>
        string GetHelpUri();
    }
}
