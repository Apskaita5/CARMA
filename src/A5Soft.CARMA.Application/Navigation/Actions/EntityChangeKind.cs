namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// How an entity changed (<see cref="EntityChange"/>).
    /// </summary>
    public enum EntityChangeKind
    {
        /// <summary>The entity was created: a list whose rows show, offer or track its type fetches again
        /// (<see cref="ActionCatalog.RefreshesList"/>).</summary>
        Created,

        /// <summary>The entity was changed: its rows are replaced or refreshed.</summary>
        Updated,

        /// <summary>The entity was deleted: its rows are removed, rows tracking it are refreshed.</summary>
        Deleted
    }
}
