using System.Collections.Generic;

namespace A5Soft.CARMA.Domain.Metadata
{
    /// <summary>
    /// How a lookup is displayed in a (multi column) choice control.
    /// </summary>
    /// <remarks>
    /// <para>Declared on a lookup class by <see cref="DataAnnotations.LookupDisplayAttribute"/>; without it, the lookup
    /// is shown by its <c>ToString()</c> both in the closed control and in a single column dropdown
    /// (<see cref="SelectedMember"/> is null and <see cref="ListMembers"/> empty). Declared with a selected member only,
    /// the dropdown still shows a single <c>ToString()</c> column.</para>
    /// <para>Conventions (checked by <see cref="Conventions.DomainConventions"/>): declared only on lookups
    /// (<see cref="ILookup{T}"/>); the members are public instance properties of the lookup that are not ignored by
    /// metadata.</para>
    /// </remarks>
    public interface ILookupDisplayMetadata
    {
        /// <summary>Gets the property shown in the closed control; null for <c>ToString()</c>.</summary>
        string SelectedMember { get; }

        /// <summary>Gets the properties shown as columns of the dropdown list; empty for a single column showing
        /// <c>ToString()</c>.</summary>
        IReadOnlyList<string> ListMembers { get; }

        /// <summary>
        /// Gets the text shown in the closed control for a lookup: its selected member's value as text, or its
        /// <c>ToString()</c> if none is declared. Empty string for null.
        /// </summary>
        /// <param name="lookup">a lookup instance of the described type</param>
        string GetSelectedText(object lookup);
    }
}
