namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// What happens to a row (or, for a list action without rows, to the list) once an action has run.
    /// </summary>
    public enum RowOutcome
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>The row is replaced by a new one, made from the old row and the use case result
        /// (e.g. <c>row.WithSent(result.By, result.At)</c>); rows are never changed in place.</summary>
        Replace,

        /// <summary>The row is removed from the list.</summary>
        Remove,

        /// <summary>The row (or the list) is out of date: the GUI fetches it again.</summary>
        Refresh
    }
}
