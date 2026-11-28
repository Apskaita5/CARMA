namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// What a view does with a row after a change (<see cref="ActionOutcome.RowChanges"/>,
    /// <see cref="ActionCatalog.GetRowChange"/>).
    /// </summary>
    public sealed class RowChange
    {
        internal RowChange(object row, RowOutcome outcome, object newRow = null)
        {
            Row = row;
            Outcome = outcome;
            NewRow = newRow;
        }


        /// <summary>Gets the row.</summary>
        public object Row { get; }

        /// <summary>Gets what happens to the row.</summary>
        public RowOutcome Outcome { get; }

        /// <summary>Gets the row that replaces it (<see cref="RowOutcome.Replace"/>); null otherwise.</summary>
        public object NewRow { get; }


        /// <inheritdoc />
        public override string ToString() => $"{Outcome} {Row}";
    }
}
