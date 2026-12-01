using System;
using System.Linq;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Declares how a lookup is displayed in a (multi column) choice control: the property shown in the closed control
    /// and the properties shown as dropdown columns. Without it, a lookup is shown by its <c>ToString()</c> in a single
    /// column.
    /// </summary>
    /// <remarks>
    /// Conventions (checked when the metadata is built and by <see cref="Conventions.DomainConventions"/>): only on
    /// lookups (<see cref="ILookup{T}"/>); every member is a public instance property of the lookup that is not ignored
    /// by metadata, named by <c>nameof</c>; no member is listed twice.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class LookupDisplayAttribute : Attribute
    {
        /// <summary>
        /// Declares how a lookup is displayed.
        /// </summary>
        /// <param name="selectedMember">the property shown in the closed control</param>
        /// <param name="listMembers">the properties shown as dropdown columns; none for a single <c>ToString()</c>
        /// column</param>
        public LookupDisplayAttribute(string selectedMember, params string[] listMembers)
        {
            if (selectedMember.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(selectedMember));
            SelectedMember = selectedMember.Trim();
            ListMembers = (listMembers ?? Array.Empty<string>())
                .Where(m => !m.IsNullOrWhiteSpace()).Select(m => m.Trim()).ToArray();
        }


        /// <summary>
        /// Gets the property shown in the closed control.
        /// </summary>
        public string SelectedMember { get; }

        /// <summary>
        /// Gets the properties shown as dropdown columns.
        /// </summary>
        public string[] ListMembers { get; }
    }
}
