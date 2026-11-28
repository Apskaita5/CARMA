using A5Soft.CARMA.Application.Navigation.Actions;

namespace A5Soft.CARMA.Application.Navigation.UserMenus
{
    /// <summary>
    /// A tenant the current user may enter (<see cref="IUserMenuProvider.GetTenantsAsync"/>).
    /// </summary>
    public sealed class TenantEntry
    {
        internal TenantEntry(string id, string name, bool isCurrent, ActionItem enter, object row)
        {
            Id = id;
            Name = name;
            IsCurrent = isCurrent;
            Enter = enter;
            Row = row;
        }


        /// <summary>Gets the tenant's identifier.</summary>
        public string Id { get; }

        /// <summary>Gets the tenant's name.</summary>
        public string Name { get; }

        /// <summary>Gets whether the user is within this tenant: it is marked, not offered.</summary>
        public bool IsCurrent { get; }

        /// <summary>Gets the action entering the tenant (run it with the <see cref="IActionExecutor"/>; its outcome
        /// changes the session, <see cref="ActionOutcome.SessionChanged"/>); null for the current tenant.</summary>
        public ActionItem Enter { get; }

        /// <summary>Gets the query's row of the tenant, e.g. for more details.</summary>
        public object Row { get; }


        /// <inheritdoc />
        public override string ToString() => Name;
    }
}
