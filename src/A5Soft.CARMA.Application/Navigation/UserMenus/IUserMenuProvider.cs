using A5Soft.CARMA.Domain;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace A5Soft.CARMA.Application.Navigation.UserMenus
{
    /// <summary>
    /// Gives the user menu of the scope (<see cref="UserMenuDefinition"/>): only the items the scope's identity may
    /// invoke. The GUI shows it on its own or within its main menu, and runs its items with the
    /// <see cref="Actions.IActionExecutor"/>.
    /// </summary>
    [Service(ServiceLifetime.Scoped)]
    public interface IUserMenuProvider
    {
        /// <summary>
        /// Gets the user menu, without the tenants (<see cref="GetTenantsAsync"/>).
        /// </summary>
        /// <returns>the menu; with the header only if the app declares none</returns>
        /// <exception cref="InvalidOperationException">an item requires confirmation, but its use case metadata has no
        /// confirmation question (checked once, on the first call)</exception>
        UserMenu GetMenu();

        /// <summary>
        /// Gets the tenants the current user may enter, through the app's query use case (which caches as it sees fit),
        /// e.g. when the GUI opens the tenants group.
        /// </summary>
        /// <param name="cancellationToken">a token to cancel the query</param>
        /// <returns>the tenants, in the query's order; none if the menu has no tenants group
        /// (<see cref="UserMenu.HasTenants"/>)</returns>
        /// <remarks>A failure of the query is thrown, as by the use case.</remarks>
        Task<IReadOnlyList<TenantEntry>> GetTenantsAsync(CancellationToken cancellationToken = default);
    }
}
