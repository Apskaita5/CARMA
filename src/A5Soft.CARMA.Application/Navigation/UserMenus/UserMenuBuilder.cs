using A5Soft.CARMA.Application.Navigation.Actions;
using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Application.Navigation.UserMenus.Model;
using System;

namespace A5Soft.CARMA.Application.Navigation.UserMenus
{
    /// <summary>
    /// Declares the app's user menu (<see cref="UserMenuDefinition"/>).
    /// </summary>
    public sealed class UserMenuBuilder
    {
        private readonly UserMenuParts _parts;


        internal UserMenuBuilder(UserMenuParts parts)
        {
            _parts = parts;
        }


        /// <summary>The current user's profile: opens the use case's form (with no reference: the use case knows its
        /// user). The GUI may also open it from the user's name.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public UserMenuItemOptions Profile<TUseCase>() where TUseCase : class
        {
            Require(null == _parts.Profile, "The user menu has a profile already.");
            _parts.Profile = _parts.Add(ActionKind.Navigate, typeof(TUseCase));
            return new UserMenuItemOptions(_parts.Profile);
        }

        /// <summary>
        /// The tenants the current user may enter (a tenant based app only): loaded when the GUI opens them
        /// (<see cref="IUserMenuProvider.GetTenantsAsync"/>), each entered by the enter use case.
        /// </summary>
        /// <param name="id">gets a tenant's identifier from its row, as the enter use case takes it</param>
        /// <param name="name">gets a tenant's name from its row, as the GUI shows it</param>
        /// <typeparam name="TQueryUseCase">the query use case of the enterable tenants: takes no argument (a cancellation
        /// token aside), returns a list of <typeparamref name="TRow"/>; it caches as it sees fit</typeparam>
        /// <typeparam name="TEnterUseCase">the use case entering a tenant: takes the tenant's identifier (a string), e.g.
        /// implemented by deriving from <see cref="UseCases.Session.EnterTenantUseCaseBase{TAppContext, TIdentity}"/></typeparam>
        /// <typeparam name="TRow">the row type of the query</typeparam>
        public void Tenants<TQueryUseCase, TEnterUseCase, TRow>(Func<TRow, string> id, Func<TRow, string> name)
            where TQueryUseCase : class
            where TEnterUseCase : class
            where TRow : class
        {
            if (null == id) throw new ArgumentNullException(nameof(id));
            if (null == name) throw new ArgumentNullException(nameof(name));
            Require(null == _parts.Tenants, "The user menu has tenants already.");

            var enter = _parts.Add(ActionKind.Execute, typeof(TEnterUseCase));
            enter.ArgumentType = typeof(string);
            enter.Argument = tenantId => tenantId;
            enter.EndsSession = true;
            _parts.Tenants = new UserMenuParts.TenantSource(typeof(TQueryUseCase), typeof(TRow), enter,
                r => id((TRow)r), r => name((TRow)r));
        }

        /// <summary>An own page of the current user (e.g. my calendar): opens the use case's form, with no reference.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public UserMenuItemOptions Navigate<TUseCase>() where TUseCase : class
            => Item(ActionKind.Navigate, typeof(TUseCase));

        /// <summary>An own dialog of the current user: opens the use case's dialog, with no reference.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public UserMenuItemOptions Dialog<TUseCase>() where TUseCase : class
            => Item(ActionKind.Dialog, typeof(TUseCase));

        /// <summary>An own command of the current user: invokes the use case, which takes no argument.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public UserMenuItemOptions Execute<TUseCase>() where TUseCase : class
            => Item(ActionKind.Execute, typeof(TUseCase));

        /// <summary>Leaves the current tenant (shown within a tenant only), e.g. implemented by deriving from
        /// <see cref="UseCases.Session.LeaveTenantUseCaseBase{TAppContext, TIdentity}"/>; takes no argument.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public UserMenuItemOptions LeaveTenant<TUseCase>() where TUseCase : class
        {
            Require(null == _parts.LeaveTenant, "The user menu leaves the tenant already.");
            _parts.LeaveTenant = _parts.Add(ActionKind.Execute, typeof(TUseCase));
            _parts.LeaveTenant.EndsSession = true;
            return new UserMenuItemOptions(_parts.LeaveTenant);
        }

        /// <summary>Logs out (shown to an authenticated user), e.g. implemented by deriving from
        /// <see cref="UseCases.Session.LogoutUseCaseBase{TAppContext, TIdentity}"/>; takes no argument.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public UserMenuItemOptions Logout<TUseCase>() where TUseCase : class
        {
            Require(null == _parts.Logout, "The user menu logs out already.");
            _parts.Logout = _parts.Add(ActionKind.Execute, typeof(TUseCase));
            _parts.Logout.EndsSession = true;
            return new UserMenuItemOptions(_parts.Logout);
        }

        /// <summary>Logs in: opens the login use case's form (shown to an anonymous scope, or one still waiting for its
        /// second factor, instead of every other item).</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public UserMenuItemOptions Login<TUseCase>() where TUseCase : class
        {
            Require(null == _parts.Login, "The user menu logs in already.");
            _parts.Login = _parts.Add(ActionKind.Navigate, typeof(TUseCase));
            return new UserMenuItemOptions(_parts.Login);
        }


        private UserMenuItemOptions Item(ActionKind kind, Type useCaseType)
        {
            var item = _parts.Add(kind, useCaseType);
            _parts.Items.Add(item);
            return new UserMenuItemOptions(item);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
