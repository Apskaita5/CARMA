using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation.Actions;
using A5Soft.CARMA.Application.Navigation.UserMenus.Model;
using System;

namespace A5Soft.CARMA.Application.Navigation.UserMenus
{
    /// <summary>
    /// What a plugin adds to the user menu (<see cref="IPluginMenu.ExtendUserMenu"/>): own pages, dialogs and commands
    /// of the current user, with the plugin's own use cases, shown after the app's items. The user menu is the same in
    /// every tenant: the items show whatever the tenant, and their use cases are not tenant scoped.
    /// </summary>
    public sealed class PluginUserMenuBuilder
    {
        private readonly UserMenuParts _parts;
        private readonly PluginAssembly _plugin;


        internal PluginUserMenuBuilder(UserMenuParts parts, PluginAssembly plugin)
        {
            _parts = parts;
            _plugin = plugin;
        }


        /// <summary>An own page of the current user: opens the use case's form, with no reference.</summary>
        /// <typeparam name="TUseCase">the plugin's use case interface</typeparam>
        public UserMenuItemOptions Navigate<TUseCase>() where TUseCase : class => Item(ActionKind.Navigate, typeof(TUseCase));

        /// <summary>An own dialog of the current user: opens the use case's dialog, with no reference.</summary>
        /// <typeparam name="TUseCase">the plugin's use case interface</typeparam>
        public UserMenuItemOptions Dialog<TUseCase>() where TUseCase : class => Item(ActionKind.Dialog, typeof(TUseCase));

        /// <summary>An own command of the current user: invokes the use case, which takes no argument.</summary>
        /// <typeparam name="TUseCase">the plugin's use case interface</typeparam>
        public UserMenuItemOptions Execute<TUseCase>() where TUseCase : class => Item(ActionKind.Execute, typeof(TUseCase));


        private UserMenuItemOptions Item(ActionKind kind, Type useCaseType)
        {
            var item = _parts.Add(kind, useCaseType, _plugin.Menu?.GetType() ?? _plugin.Assembly.GetType());
            item.PluginId = _plugin.Id;
            _parts.PluginItems.Add((_plugin, item));
            return new UserMenuItemOptions(item);
        }
    }
}
