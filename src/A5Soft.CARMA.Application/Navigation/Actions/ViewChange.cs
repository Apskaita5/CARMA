namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// What an open form or details view of an entity does after a change of the entity
    /// (<see cref="ActionCatalog.GetViewChange"/>).
    /// </summary>
    public enum ViewChange
    {
        /// <summary>Nothing: the change is not of its entity.</summary>
        None,

        /// <summary>The entity was changed: the view fetches it again.</summary>
        Reload,

        /// <summary>The entity was deleted: the view closes.</summary>
        Close
    }
}
