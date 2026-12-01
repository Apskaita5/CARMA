using System;

namespace A5Soft.CARMA.Domain.Metadata
{
    /// <summary>
    /// Operations a list (grid) offers for a column of list items, over the rows already loaded.
    /// </summary>
    /// <remarks>
    /// <para>Declared per property by <see cref="DataAnnotations.ListColumnAttribute"/>; a property without it offers
    /// none (<see cref="None"/>). There are no class level defaults.</para>
    /// <para>Conventions (checked by <see cref="Conventions.DomainConventions"/>): only the operations applicable to the
    /// property's data kind are declared (<see cref="DataKindExtensions.GetApplicableListOperations"/>). Server side
    /// search and filtering go through query criteria, not through these.</para>
    /// </remarks>
    [Flags]
    public enum ListOperations
    {
        /// <summary>No list operation.</summary>
        None = 0,
        /// <summary>Rows can be sorted by the column.</summary>
        Sort = 1,
        /// <summary>The column is included in a text search over the rows.</summary>
        Search = 2,
        /// <summary>Rows can be filtered by the column values.</summary>
        Filter = 4,
        /// <summary>Rows can be grouped by the column values.</summary>
        Group = 8,
        /// <summary>All the list operations.</summary>
        All = Sort | Search | Filter | Group
    }
}
