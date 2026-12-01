using System;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Declares the role of a list item property as a list (grid) column: the operations offered over the loaded rows
    /// and its summary (totals row). A property without it offers no operation and has no summary; there are no class
    /// level defaults.
    /// </summary>
    /// <remarks>
    /// Conventions (checked when the metadata is built and by <see cref="Conventions.DomainConventions"/>): only on list
    /// items, i.e. query result items (<see cref="QueryResultItemBase"/>) and domain objects that are not lookups
    /// (child entities in a <see cref="DomainBindingList{TChild}"/>); the operations are applicable to the property's data kind
    /// (<see cref="DataKindExtensions.GetApplicableListOperations"/>), as is the summary
    /// (<see cref="DataKindExtensions.SupportsSummary"/>).
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class ListColumnAttribute : Attribute
    {
        /// <summary>
        /// Declares a list column.
        /// </summary>
        /// <param name="operations">the list operations offered for the column</param>
        public ListColumnAttribute(ListOperations operations)
        {
            Operations = operations;
        }


        /// <summary>
        /// Gets the list operations offered for the column.
        /// </summary>
        public ListOperations Operations { get; }

        /// <summary>
        /// Gets or sets the summary of the column; <see cref="SummaryKind.None"/> by default.
        /// </summary>
        public SummaryKind Summary { get; set; }
    }
}
