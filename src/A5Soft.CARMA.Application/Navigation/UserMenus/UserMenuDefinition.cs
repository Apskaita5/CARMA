using A5Soft.CARMA.Application.Navigation.UserMenus.Model;

namespace A5Soft.CARMA.Application.Navigation.UserMenus
{
    /// <summary>
    /// Declares the app's user menu: the self-service items of the current user (profile, other own pages), entering and
    /// leaving tenants, logging out and in. At most one per app, in an app assembly; plugins add their items through
    /// <see cref="IPluginMenu.ExtendUserMenu"/>. The GUI gets it from the <see cref="IUserMenuProvider"/> and shows it
    /// on its own (e.g. a Blazor app's top-right user component) or as a group of its main menu.
    /// </summary>
    /// <example>
    /// <code>
    /// public sealed class AppUserMenu : UserMenuDefinition
    /// {
    ///     protected override void Build(UserMenuBuilder menu)
    ///     {
    ///         menu.Profile&lt;IFetchMyProfile&gt;();
    ///         menu.Tenants&lt;IFetchMyTenants, IEnterTenant, MyTenantItem&gt;(t =&gt; t.Id, t =&gt; t.Name);
    ///         menu.Navigate&lt;IFetchMyCalendar&gt;();
    ///         menu.LeaveTenant&lt;ILeaveTenant&gt;();
    ///         menu.Logout&lt;ILogout&gt;().Confirm();
    ///         menu.Login&lt;ILogin&gt;();
    ///     }
    /// }
    /// </code>
    /// </example>
    /// <remarks>
    /// <para>The user menu is the same in every tenant: its use cases are not tenant scoped, except entering and
    /// leaving a tenant; plugin items come from every installed plugin, whatever the tenant.</para>
    /// <para>Its sections come in a fixed order (<see cref="UserMenu"/>), whatever the order of the declarations.</para>
    /// <para>A definition has a public parameterless constructor; it is created once, at startup, and holds no state.</para>
    /// </remarks>
    public abstract class UserMenuDefinition
    {
        /// <summary>
        /// Declares the user menu.
        /// </summary>
        /// <param name="menu">the builder</param>
        protected abstract void Build(UserMenuBuilder menu);

        internal void Collect(UserMenuParts parts) => Build(new UserMenuBuilder(parts));
    }
}
