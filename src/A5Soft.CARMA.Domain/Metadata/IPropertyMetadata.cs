using System;

namespace A5Soft.CARMA.Domain.Metadata
{
    /// <summary>
    /// Common interface for property metadata localization provider.
    /// </summary>
    /// <remarks>
    /// <para>Every public instance property of an entity has metadata, displayed or not, except those marked
    /// <see cref="DataAnnotations.IgnorePropertyMetadataAttribute"/>; the validation engine relies on it.</para>
    /// <para>Conventions (checked when the metadata is built, <see cref="Conventions.DomainConventions"/>, unless noted):</para>
    /// <list type="bullet">
    /// <item>a property a user sees carries <see cref="DataAnnotations.DisplayAttribute"/> with a resource key, and its
    /// declaring assembly declares <see cref="DataAnnotations.DisplayResourcesAttribute"/>; the resources hold the
    /// Name and Description members of the key in every culture (checked by
    /// <c>A5Soft.CARMA.Application.Conventions.CarmaConventions</c>);</item>
    /// <item>a declared <see cref="DataAnnotations.DataKindAttribute"/> is compatible with the property type, a round
    /// order only for fractional kinds and within the type's precision, a line count only for multi line kinds; a
    /// round order equals the significant digits of the numeric rules on the same property (use app level constants
    /// for both);</item>
    /// <item><see cref="DataAnnotations.ListColumnAttribute"/> only on list items (query result items and domain
    /// objects that are not lookups, i.e. child entities), with operations and summary applicable to the data
    /// kind;</item>
    /// <item><see cref="DataAnnotations.VisibleWhenAttribute"/> references a bool property of the entity.</item>
    /// </list>
    /// </remarks>
    public interface IPropertyMetadata
    {
        /// <summary>
        /// Gets the type of the entity described (the type the metadata was built for, not necessarily the type that
        /// declares the property).
        /// </summary>
        Type EntityType { get; }

        /// <summary>
        /// Gets the type that declares the property (the entity type or one of its base types or interfaces).
        /// </summary>
        Type DeclaringType { get; }

        /// <summary>
        /// Gets the name of this property.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets a value that indicates whether the property has no public setter.
        /// </summary>
        bool IsReadOnly { get; }

        /// <summary>
        /// Gets the type of this property (value).
        /// </summary>
        Type PropertyType { get; }

        /// <summary>
        /// Gets whether a <see cref="DataAnnotations.DisplayAttribute"/> is declared for the property (directly or
        /// inherited), i.e. whether the property is meant to be shown to a user.
        /// </summary>
        bool IsDisplayDefined { get; }

        /// <summary>
        /// Gets the kind of the value: declared by <see cref="DataAnnotations.DataKindAttribute"/> or inferred from the
        /// property type (<see cref="DataKindExtensions.InferFrom"/>).
        /// </summary>
        DataKind DataKind { get; }

        /// <summary>
        /// Gets the number of decimal places the value is rounded to: declared for fractional kinds, 0 for integral
        /// kinds, otherwise null.
        /// </summary>
        int? RoundOrder { get; }

        /// <summary>
        /// Gets the suggested visible line count for multi line kinds; null if not declared.
        /// </summary>
        int? SuggestedLines { get; }

        /// <summary>
        /// Gets whether the property is included in an export: false only if
        /// <see cref="DataAnnotations.ExcludeFromExportAttribute"/> is declared, whether displayed or not.
        /// </summary>
        bool IsExportable { get; }

        /// <summary>
        /// Gets the list operations offered for the property as a list column
        /// (<see cref="DataAnnotations.ListColumnAttribute"/>); <see cref="ListOperations.None"/> if not declared.
        /// </summary>
        ListOperations ListOperations { get; }

        /// <summary>
        /// Gets the summary of the property as a list column (<see cref="DataAnnotations.ListColumnAttribute.Summary"/>);
        /// <see cref="SummaryKind.None"/> if not declared.
        /// </summary>
        SummaryKind Summary { get; }

        /// <summary>
        /// Gets the enum metadata if the property is an enum or a nullable enum; otherwise null.
        /// </summary>
        IEnumMetadata EnumMetadata { get; }

        /// <summary>
        /// Gets the name of the bool property the visibility of this property depends on
        /// (<see cref="DataAnnotations.VisibleWhenAttribute"/>); null if always visible. A GUI reevaluates
        /// <see cref="IsVisible"/> when it changes.
        /// </summary>
        string VisibilityDependsOn { get; }


        /// <summary>
        /// Gets a localized value that is used for display in the UI (typically used as the field label).
        /// </summary>
        /// <returns>a localized value; the split property name if none</returns>
        string GetDisplayName();

        /// <summary>
        /// Gets a localized value that is used for the grid column label.
        /// </summary>
        /// <returns>a localized value; the display name if none</returns>
        string GetDisplayShortName();

        /// <summary>
        /// Gets a localized value that is used to display a description in the UI
        /// (typically used as a tooltip or description UI element).
        /// </summary>
        /// <returns>a localized value; empty string if none</returns>
        string GetDisplayDescription();

        /// <summary>
        /// Gets a localized value that will be used to set the watermark for prompts in the UI.
        /// </summary>
        /// <returns>a localized value; empty string if none</returns>
        string GetDisplayPrompt();

        /// <summary>
        /// Gets a localized hint on how to fill in the value (e.g. "Leave empty to number automatically"), shown for an
        /// editable property in addition to the description.
        /// </summary>
        /// <returns>a localized value; empty string if none</returns>
        string GetDisplayEditHint();

        /// <summary>
        /// Gets a localized text for a null value (e.g. "Unlimited", "None").
        /// </summary>
        /// <returns>a localized value; empty string if none or if the property is neither a nullable value type nor
        /// a lookup</returns>
        string GetDisplayNullValue();

        /// <summary>
        /// Gets the order weight of the column (field).
        /// </summary>
        /// <remarks>Columns (fields) are sorted in increasing order based on the order value. Columns (fields)
        /// without an explicit order have the order value
        /// <see cref="DataAnnotations.DisplayAttribute.DefaultOrder"/> (10000), which lets explicitly ordered fields be
        /// displayed before and after them. Negative values are valid.</remarks>
        int GetDisplayOrder();

        /// <summary>
        /// Gets a probable display width in characters, derived from the data kind, the property type and the round
        /// order (for an enum, from its longest localized value name in the current UI culture); 0 for no hint
        /// (children, other values). A GUI may combine it with the constraints of the validation engine, e.g. a max
        /// length.
        /// </summary>
        int GetDisplayWidthHint();

        /// <summary>
        /// Gets whether the property is visible for an entity instance (<see cref="VisibilityDependsOn"/>);
        /// true if no visibility condition is declared.
        /// </summary>
        /// <param name="instance">the entity instance</param>
        bool IsVisible(object instance);

        /// <summary>
        /// Gets a property value for the entity instance.
        /// </summary>
        /// <param name="instance">the entity instance to get a property value for</param>
        /// <returns>a property value for the entity instance</returns>
        object GetValue(object instance);
    }
}
