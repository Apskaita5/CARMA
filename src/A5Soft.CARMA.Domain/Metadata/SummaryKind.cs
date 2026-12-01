namespace A5Soft.CARMA.Domain.Metadata
{
    /// <summary>
    /// Summary (totals row) of a list column, computed over the rows already loaded.
    /// </summary>
    /// <remarks>
    /// <para>Declared per property by <see cref="DataAnnotations.ListColumnAttribute.Summary"/>; a property without
    /// it has none (<see cref="None"/>).</para>
    /// <para>Conventions (checked by <see cref="Conventions.DomainConventions"/>): the summary is applicable to the
    /// property's data kind (<see cref="DataKindExtensions.SupportsSummary"/>). For paged or server side query results
    /// the totals come from the query itself; the summary only declares the intent.</para>
    /// </remarks>
    public enum SummaryKind
    {
        /// <summary>No summary.</summary>
        None = 0,
        /// <summary>Sum of the column values.</summary>
        Sum,
        /// <summary>Average of the column values.</summary>
        Average,
        /// <summary>Minimum of the column values.</summary>
        Min,
        /// <summary>Maximum of the column values.</summary>
        Max,
        /// <summary>Count of the rows with a (non null) value.</summary>
        Count
    }
}
