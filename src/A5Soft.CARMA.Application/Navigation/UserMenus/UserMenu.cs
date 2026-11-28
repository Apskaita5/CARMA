using A5Soft.CARMA.Application.Navigation.Actions;
using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Application.Navigation.UserMenus
{
    /// <summary>
    /// The user menu of the scope (<see cref="IUserMenuProvider.GetMenu"/>), in a fixed order: the header, the tenants
    /// (loaded when opened), the profile, the app's items, the plugins' items, and the session items. Only the items the
    /// scope may invoke are present. An anonymous scope, or one still waiting for its second factor, has the header and
    /// the login item only.
    /// </summary>
    /// <remarks>Run every item with the <see cref="IActionExecutor"/>; an item that changes the session
    /// (<see cref="Actions.Model.ActionDeclaration.EndsSession"/>) asks the GUI to start a new scope
    /// (<see cref="ActionOutcome.SessionChanged"/>).</remarks>
    public sealed class UserMenu
    {
        private static readonly IReadOnlyList<ActionItem> NoItems = Array.Empty<ActionItem>();


        internal UserMenu(UserMenuHeader header, bool hasTenants, ActionItem profile, IReadOnlyList<ActionItem> items,
            IReadOnlyList<ActionItem> pluginItems, IReadOnlyList<ActionItem> sessionItems)
        {
            Header = header;
            HasTenants = hasTenants;
            Profile = profile;
            Items = items ?? NoItems;
            PluginItems = pluginItems ?? NoItems;
            SessionItems = sessionItems ?? NoItems;
        }


        /// <summary>Gets who the current user is.</summary>
        public UserMenuHeader Header { get; }

        /// <summary>Gets whether the menu has the tenants group (a tenant based app, an authenticated user who may enter
        /// tenants): the GUI loads them when the group opens (<see cref="IUserMenuProvider.GetTenantsAsync"/>); the list
        /// may turn out empty.</summary>
        public bool HasTenants { get; }

        /// <summary>Gets the profile item; null for none.</summary>
        public ActionItem Profile { get; }

        /// <summary>Gets the app's items, in declaration order.</summary>
        public IReadOnlyList<ActionItem> Items { get; }

        /// <summary>Gets the plugins' items, by plugin name, each plugin's in its declaration order; the GUI shows them
        /// after a separator.</summary>
        public IReadOnlyList<ActionItem> PluginItems { get; }

        /// <summary>Gets the session items, last: leave tenant (within a tenant) and log out; or log in (an anonymous
        /// scope, or one waiting for its second factor).</summary>
        public IReadOnlyList<ActionItem> SessionItems { get; }
    }
}
