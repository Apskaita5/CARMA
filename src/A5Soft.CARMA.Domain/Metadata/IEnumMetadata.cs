using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Domain.Metadata
{
    /// <summary>
    /// Metadata of an enum type: its values with their localized texts, for display and for choice lists
    /// (incl. checkbox lists for flags enums).
    /// </summary>
    /// <remarks>
    /// <para>Got by <see cref="IMetadataProvider.GetEnumMetadata(Type)"/>, by
    /// <see cref="IPropertyMetadata.EnumMetadata"/> for an enum property, or used implicitly by the
    /// <c>GetEnumDisplayName()</c> family of extensions; built once per enum type and cached. The texts are resolved on
    /// every call, so they follow the current UI culture.</para>
    /// <para>Conventions: an enum value shown to a user carries <see cref="DataAnnotations.DisplayAttribute"/> with a
    /// resource key (its assembly declares <see cref="DataAnnotations.DisplayResourcesAttribute"/>; checked when the
    /// metadata is built) and the resources hold its Name in every culture (checked by
    /// <c>A5Soft.CARMA.Application.Conventions.CarmaConventions</c>); a value without it is displayed by its member name. A value no longer to be chosen is marked <see cref="ObsoleteAttribute"/>
    /// rather than removed: existing data still displays it.</para>
    /// </remarks>
    public interface IEnumMetadata
    {
        /// <summary>Gets the enum type described.</summary>
        Type EnumType { get; }

        /// <summary>Gets the underlying (integral) type of the enum.</summary>
        Type UnderlyingType { get; }

        /// <summary>Gets whether the enum is a flags enum.</summary>
        bool IsFlags { get; }

        /// <summary>Gets all the defined values in display order (<see cref="IEnumValueMetadata.Order"/>,
        /// then value, as the enum's underlying type orders it); aliases (members of the same value) included.</summary>
        IReadOnlyList<IEnumValueMetadata> Values { get; }

        /// <summary>
        /// Gets the metadata of a value by exact match; null if the value is not defined (incl. flag combinations
        /// without a member of their own).
        /// </summary>
        /// <param name="value">an enum value (boxed) or its underlying integral value</param>
        IEnumValueMetadata GetValueMetadata(object value);

        /// <summary>
        /// Gets the metadata of a value by member name; null if not found.
        /// </summary>
        /// <param name="name">an enum member name (case sensitive)</param>
        IEnumValueMetadata GetValueMetadata(string name);

        /// <summary>
        /// Gets a localized name of a value; flag combinations are composed of their parts (a member of exactly the
        /// combination is preferred). Empty string for null.
        /// </summary>
        /// <param name="value">an enum value (boxed) or its underlying integral value</param>
        string GetDisplayName(object value);

        /// <summary>
        /// Gets a localized short name of a value; composed for flag combinations as the name. Empty string for null.
        /// </summary>
        /// <param name="value">an enum value (boxed) or its underlying integral value</param>
        string GetDisplayShortName(object value);

        /// <summary>
        /// Gets a localized description of a value; composed for flag combinations as the name. Empty string for null.
        /// </summary>
        /// <param name="value">an enum value (boxed) or its underlying integral value</param>
        string GetDisplayDescription(object value);

        /// <summary>
        /// Gets the single bit values set in a flags value (empty for zero), or, for an enum that is not a flags enum,
        /// the value itself if defined (otherwise empty). Each distinct value once, in display order.
        /// </summary>
        /// <param name="value">an enum value (boxed) or its underlying integral value</param>
        IReadOnlyList<IEnumValueMetadata> GetSetFlags(object value);

        /// <summary>
        /// Gets the raw part of a value that no defined value covers: for a flags enum the bits without a single bit
        /// member, otherwise the whole raw value if it is not defined; 0 if fully defined.
        /// </summary>
        /// <param name="value">an enum value (boxed) or its underlying integral value</param>
        long GetUndefinedBits(object value);

        /// <summary>
        /// Toggles one flag in a flags value, preserving every other bit (incl. undefined ones). A GUI toggles the
        /// current value rather than rebuilding it from the checked items, which would lose bits not shown.
        /// </summary>
        /// <param name="value">the current value (boxed enum, its underlying integral value or null for none)</param>
        /// <param name="flag">a single bit value of this enum</param>
        /// <returns>the new value (boxed enum)</returns>
        object ToggleFlag(object value, IEnumValueMetadata flag);
    }
}
