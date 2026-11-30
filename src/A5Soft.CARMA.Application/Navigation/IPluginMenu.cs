using A5Soft.CARMA.Application.Navigation.MainMenus;
using A5Soft.CARMA.Application.Navigation.UserMenus;

namespace A5Soft.CARMA.Application.Navigation
{
    /// <summary>
    /// A plugin's part of the main menu: its own group in the plugins' group (wherever the app places it,
    /// <see cref="MenuBuilder.PluginsGroup"/>, <see cref="Build"/>), a group of its own at the top level (where the app
    /// marks the place, <see cref="MenuBuilder.PluginTopGroups"/>, <see cref="BuildTopGroup"/>), and items appended to
    /// the app's groups that the app opens to plugins (<see cref="Extend"/>); and items of the user menu
    /// (<see cref="ExtendUserMenu"/>). At most one class per plugin assembly, with a public parameterless constructor (checked at startup).
    /// Its main menu part is used for the tenants the plugin is assigned to; its user menu items for everyone, as the user menu is the same in every tenant.
    /// </summary>
    /// <remarks>
    /// <para>A plugin only adds: it cannot change, reorder or remove the app's items, and it adds only its own use
    /// cases. The plugins' groups are sorted by their labels, in the current UI culture; the plugins' top level groups
    /// are in the order of the plugins' registration. A plugin's group that ends up without any use case item is left
    /// out of the menu. Plugins cannot extend each other's groups.</para>
    /// <para>The group in the plugins' group carries the plugin's name (<see cref="PluginName"/>); the top level group
    /// is named after its function (<see cref="TopMenuName"/>). If the app forbids top level groups (it does not mark
    /// their place), the top level group becomes the plugin's group in the plugins' group, labelled with the plugin's
    /// name; unless the plugin has a group there already, when its top level group is left out.</para>
    /// <para>A plugin changes what an app's item does by other means: its own form for the app's use case, in the
    /// GUI's form registry, or its own implementation of the app's use case, in its services.</para>
    /// </remarks>
    public interface IPluginMenu
    {
        /// <summary>
        /// Gets the text key of the plugin's name, as the user should see it: the label of the plugin's group in the
        /// plugins' group. The texts of a plugin's menu are the entries <c>{text key}_MenuText</c> in the resources its
        /// menu class's assembly declares (<c>[assembly: DisplayResources(...)]</c>, the plugin's own first, then the
        /// host's, so it may reuse the host's texts). If the text is missing, the label is the plugin's display name
        /// (<see cref="IoC.Plugins.PluginIdAttribute.Name"/>).
        /// </summary>
        string PluginName { get; }

        /// <summary>
        /// Gets the text key of the label of the plugin's top level group, named after its function; null (the default)
        /// for no top level group.
        /// </summary>
        string TopMenuName => null;

        /// <summary>
        /// Gets the icon of the plugin's groups (in the plugins' group and at the top level); null (the default) for
        /// none.
        /// </summary>
        string Icon => null;

        /// <summary>
        /// Builds the plugin's group in the plugins' group: subgroups (their keys prefixed with the plugin's group key,
        /// <see cref="MainMenuProviderBase.GetPluginGroupKey"/>), the plugin's own use cases and separators. The
        /// default adds nothing: a plugin without a group there.
        /// </summary>
        /// <param name="group">the builder of the plugin's group</param>
        void Build(PluginMenuBuilder group) { }

        /// <summary>
        /// Builds the plugin's top level group, if it has one (<see cref="TopMenuName"/>): subgroups (their keys
        /// prefixed with the group's key, <see cref="MainMenuProviderBase.GetPluginTopGroupKey"/>, or
        /// <see cref="MainMenuProviderBase.GetPluginGroupKey"/> when it becomes the plugin's group in the plugins'
        /// group), the plugin's own use cases and separators. Not called if the app forbids top level groups and the
        /// plugin has a group in the plugins' group. The default adds nothing.
        /// </summary>
        /// <param name="group">the builder of the plugin's top level group</param>
        void BuildTopGroup(PluginMenuBuilder group) { }

        /// <summary>
        /// Appends the plugin's own items to the app's groups that are open to plugins
        /// (<see cref="MenuBuilderBase{TBuilder}.Group"/> with openToPlugins), after the app's items. The default adds
        /// nothing.
        /// </summary>
        /// <param name="app">the builder of the additions to the app's groups</param>
        void Extend(PluginMenuExtender app) { }

        /// <summary>
        /// Adds the plugin's own items to the user menu (<see cref="UserMenuDefinition"/>), after the app's items. Called
        /// once, at startup; the items show whatever the tenant, so their use cases are not tenant scoped. The default
        /// adds nothing.
        /// </summary>
        /// <param name="userMenu">the builder of the plugin's user menu items</param>
        void ExtendUserMenu(PluginUserMenuBuilder userMenu) { }
    }
}
