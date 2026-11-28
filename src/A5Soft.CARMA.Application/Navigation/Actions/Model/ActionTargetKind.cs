namespace A5Soft.CARMA.Application.Navigation.Actions.Model
{
    /// <summary>
    /// What an action is declared for.
    /// </summary>
    public enum ActionTargetKind
    {
        /// <summary>An entity, wherever it appears: an open form, a details view, a row of it, a row offering it
        /// (<see cref="EntityActions{TEntity}"/>).</summary>
        Entity,

        /// <summary>A query result row type of its own, typically not an entity's (<see cref="RowActions{TRow}"/>).</summary>
        Row,

        /// <summary>A list, the result of a query use case: with no row or the selected rows
        /// (<see cref="ListActions{TQueryUseCase, TRow}"/>).</summary>
        List,

        /// <summary>The user menu (<see cref="UserMenus.UserMenuDefinition"/>): the same for every tenant, with no
        /// target but a tenant's identifier for entering it.</summary>
        UserMenu
    }
}
