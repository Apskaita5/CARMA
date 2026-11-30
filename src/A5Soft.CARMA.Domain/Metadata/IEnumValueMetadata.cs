using System;

namespace A5Soft.CARMA.Domain.Metadata
{
    /// <summary>
    /// Metadata of a single enum value (member).
    /// </summary>
    public interface IEnumValueMetadata
    {
        /// <summary>Gets the member name.</summary>
        string Name { get; }

        /// <summary>Gets the boxed enum value.</summary>
        object Value { get; }

        /// <summary>Gets the underlying value; a ulong value is stored unchecked.</summary>
        long RawValue { get; }

        /// <summary>Gets the display order (<see cref="DataAnnotations.DisplayAttribute.Order"/>; default
        /// <see cref="DataAnnotations.DisplayAttribute.DefaultOrder"/>).</summary>
        int Order { get; }

        /// <summary>Gets whether the member is marked <see cref="ObsoleteAttribute"/>: it is still displayed for
        /// existing data, but not offered as a new choice.</summary>
        bool IsObsolete { get; }

        /// <summary>Gets whether the value is a single bit (a flag that can be offered in a checkbox list).</summary>
        bool IsSingleBit { get; }

        /// <summary>Gets the localized name; the member name if none.</summary>
        string GetDisplayName();

        /// <summary>Gets the localized short name; the name if none.</summary>
        string GetDisplayShortName();

        /// <summary>Gets the localized description; empty string if none.</summary>
        string GetDisplayDescription();
    }
}
