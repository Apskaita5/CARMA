using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation.MainMenus.Model;
using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace A5Soft.CARMA.Application.Navigation.MainMenus
{
    /// <summary>
    /// The main menu of the scope's user, built by the <see cref="IMainMenuProvider"/>: groups and items, each use
    /// case item enabled if the user may invoke its use case.
    /// </summary>
    public sealed class MainMenu
    {
        private readonly List<MenuItem> _topItems = new List<MenuItem>();
        private readonly Dictionary<string, (MenuItem Group, string Owner, bool OpenToPlugins)> _groups
            = new Dictionary<string, (MenuItem, string, bool)>(StringComparer.Ordinal);
        private readonly IReadOnlyList<PluginAssembly> _plugins;
        private readonly List<MenuItem> _pluginGroups = new List<MenuItem>();
        private readonly List<MenuItem> _topGroups = new List<MenuItem>();
        private Place _pluginsPlace;
        private Place _topGroupsPlace;
        private int _places;
        private readonly IMetadataProvider _metadata;
        private readonly Action<MainMenu> _authorize;


        /// <summary>
        /// Creates an empty menu.
        /// </summary>
        /// <param name="metadata">the metadata provider, for the titles of the use cases</param>
        /// <param name="plugins">the tenant's plugins that have a menu: their groups and their additions to the
        /// app's groups</param>
        /// <param name="authorize">enables the items for the scope's current identity</param>
        internal MainMenu(IMetadataProvider metadata, IReadOnlyList<PluginAssembly> plugins, Action<MainMenu> authorize)
        {
            _metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
            _plugins = plugins ?? Array.Empty<PluginAssembly>();
            _authorize = authorize ?? throw new ArgumentNullException(nameof(authorize));
        }


        /// <summary>
        /// Gets the top level items of the menu.
        /// </summary>
        public IReadOnlyList<MenuItem> TopItems => _topItems;

        /// <summary>
        /// Gets a value indicating whether the app has placed the plugins' group (<see cref="MenuBuilder.PluginsGroup"/>).
        /// </summary>
        internal bool PluginsPlaced { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the app has placed the plugins' top level groups
        /// (<see cref="MenuBuilder.PluginTopGroups"/>).
        /// </summary>
        internal bool TopGroupsPlaced => null != _topGroupsPlace;

        /// <summary>
        /// Gets a value indicating whether any of the tenant's plugins has a group of its own in the plugins' group,
        /// with a use case item (<see cref="BuildPluginGroups"/>, <see cref="BuildPluginTopGroups"/>): the app must
        /// then place the plugins' group.
        /// </summary>
        internal bool HasPluginGroups => _pluginGroups.Count > 0;


        /// <summary>
        /// Finds a group by its key, at any depth.
        /// </summary>
        /// <param name="key">the key of the group, e.g. a public constant of the app's menu provider, or
        /// <see cref="MainMenuProviderBase.PluginsGroupKey"/></param>
        /// <returns>the group; null if there is none</returns>
        public MenuItem FindGroup(string key)
            => !string.IsNullOrWhiteSpace(key) && _groups.TryGetValue(key.Trim(), out var group) ? group.Group : null;

        /// <summary>
        /// Adds the GUI app's own items: actions (e.g. Settings, Exit), use case items and groups, also to the app's
        /// groups (<see cref="GuiMenuBuilder.In"/>). Only the GUI app can change the app's groups; nobody can change
        /// the plugins' groups.
        /// </summary>
        /// <remarks>The labels of the GUI app's groups and actions are resolved through the assembly that declares
        /// <paramref name="build"/> (a lambda's or a method's), from the resources it declares (see
        /// <see cref="IMetadataProvider.GetMenuText"/>).</remarks>
        /// <param name="build">builds the additions</param>
        /// <returns>this menu</returns>
        /// <exception cref="ArgumentException">the assembly of <paramref name="build"/> cannot be told (a dynamic
        /// method): use <see cref="Extend(Type, Action{GuiMenuBuilder})"/></exception>
        public MainMenu Extend(Action<GuiMenuBuilder> build)
        {
            if (null == build) throw new ArgumentNullException(nameof(build));

            return Extend(build.Method.DeclaringType ?? throw new ArgumentException(
                $"The assembly of the builder cannot be told: pass its text owner type to {nameof(Extend)}.",
                nameof(build)), build);
        }

        /// <summary>
        /// Adds the GUI app's own items, as <see cref="Extend(Action{GuiMenuBuilder})"/>, with the labels resolved
        /// through the assembly of the type given.
        /// </summary>
        /// <param name="textOwner">a type of the assembly whose resources hold the labels, e.g. the GUI's main
        /// form</param>
        /// <param name="build">builds the additions</param>
        /// <returns>this menu</returns>
        public MainMenu Extend(Type textOwner, Action<GuiMenuBuilder> build)
        {
            if (null == textOwner) throw new ArgumentNullException(nameof(textOwner));
            if (null == build) throw new ArgumentNullException(nameof(build));

            build(new GuiMenuBuilder(this, null, new MenuPart("the GUI app", textOwner, _metadata)));

            TrimSeparators();
            Refresh();

            return this;
        }

        /// <summary>
        /// Brings the menu up to date: enables the items again for the scope's current identity (e.g. after its
        /// permissions have changed), and sorts the plugins' groups again by their labels in the current UI culture
        /// (e.g. after a language switch).
        /// </summary>
        public void Refresh()
        {
            SortPluginGroups();
            _authorize(this);
        }


        internal void AddTopItem(MenuItem item) => _topItems.Add(item);

        internal void RegisterGroup(MenuItem group, string owner, bool openToPlugins = false)
        {
            if (_groups.TryGetValue(group.Name, out var existing))
                throw new InvalidOperationException(
                $"The menu has a group with the key '{group.Name}' already (from {existing.Owner}); {owner} cannot " +
                "add another.");

            _groups.Add(group.Name, (group, owner, openToPlugins));
        }

        /// <summary>
        /// Builds the group of each of the tenant's plugins in the plugins' group (<see cref="IPluginMenu.Build"/>),
        /// before the app builds its menu, and keeps those with a use case item, for <see cref="PlacePluginGroups"/>: a
        /// plugin that only extends the app's groups, or only has a top level group, has none.
        /// </summary>
        internal void BuildPluginGroups()
        {
            foreach (var plugin in _plugins)
            {
                var group = BuildGroup(plugin, MainMenuProviderBase.GetPluginGroupKey(plugin.Id),
                    plugin.Menu.PluginName, plugin.Menu.Build, plugin.Name);
                if (null != group) _pluginGroups.Add(group);
            }
        }

        /// <summary>
        /// Builds the top level group of each of the tenant's plugins that has one (<see cref="IPluginMenu.TopMenuName"/>,
        /// <see cref="IPluginMenu.BuildTopGroup"/>), after the app has built its menu, and keeps those with a use case
        /// item, for <see cref="PlacePluginGroups"/>, in the order of the plugins' registration. If the app has not
        /// placed the plugins' top level groups (<see cref="MenuBuilder.PluginTopGroups"/>), a plugin's top level group
        /// becomes its group in the plugins' group, labeled with the plugin's name; unless the plugin has a group
        /// there already, when its top level group is left out.
        /// </summary>
        internal void BuildPluginTopGroups()
        {
            foreach (var plugin in _plugins.Where(p => !string.IsNullOrWhiteSpace(p.Menu.TopMenuName)))
            {
                if (TopGroupsPlaced)
                {
                    var group = BuildGroup(plugin, MainMenuProviderBase.GetPluginTopGroupKey(plugin.Id),
                        plugin.Menu.TopMenuName, plugin.Menu.BuildTopGroup);
                    if (null != group) _topGroups.Add(group);
                }
                else
                {
                    var key = MainMenuProviderBase.GetPluginGroupKey(plugin.Id);
                    if (_pluginGroups.Any(g => g.Name == key)) continue;

                    var group = BuildGroup(plugin, key, plugin.Menu.PluginName,
                        plugin.Menu.BuildTopGroup, plugin.Name);
                    if (null != group) _pluginGroups.Add(group);
                }
            }
        }

        /// <summary>
        /// Marks the place of the plugins' group in a group (at the top level for null); the group itself is placed
        /// after the app has built its menu (<see cref="PlacePluginGroups"/>).
        /// </summary>
        /// <param name="parent">the group to place it in; null for the top level</param>
        /// <param name="app">the app's part of the menu</param>
        /// <param name="textKey">the key of the group's label in the app's resources</param>
        /// <param name="icon">the icon of the group, if any</param>
        /// <exception cref="InvalidOperationException">the plugins' group has been placed already</exception>
        internal void PlacePlugins(MenuItem parent, MenuPart app, string textKey, string icon)
        {
            if (PluginsPlaced) throw new InvalidOperationException(
                $"The plugins' group has been placed already; {app.Owner} can place it once only.");

            // the label is checked even without plugins, so that a missing text shows up in any test
            var text = app.Text(textKey);
            PluginsPlaced = true;

            _pluginsPlace = new Place(parent, null == parent ? _topItems.Count : parent.Items.Count, _places++,
                text, icon, app.Owner);
        }

        /// <summary>
        /// Marks the place of the plugins' top level groups, at the top level; the groups themselves are placed after
        /// the app has built its menu (<see cref="PlacePluginGroups"/>). The mark is not an item of the menu.
        /// </summary>
        /// <param name="parent">the group the app is building; must be null (the top level)</param>
        /// <param name="app">the app's part of the menu</param>
        /// <exception cref="InvalidOperationException">not at the top level, or placed already</exception>
        internal void PlaceTopGroups(MenuItem parent, MenuPart app)
        {
            if (null != parent) throw new InvalidOperationException(
                $"The plugins' top level groups can only be placed at the top level; {app.Owner} places them in " +
                $"group '{parent.Name}'.");
            if (TopGroupsPlaced) throw new InvalidOperationException(
                $"The plugins' top level groups have been placed already; {app.Owner} can place them once only.");

            _topGroupsPlace = new Place(null, _topItems.Count, _places++, null, null, app.Owner);
        }

        /// <summary>
        /// Places the plugins' group, with the plugins' groups sorted by their labels, if any plugin has a group there;
        /// and the plugins' top level groups, in the order of the plugins' registration; where the app has marked their
        /// places while building its menu.
        /// </summary>
        internal void PlacePluginGroups()
        {
            var inserts = new List<(Place Place, IReadOnlyList<MenuItem> Items)>();

            if (null != _pluginsPlace && _pluginGroups.Count > 0)
            {
                var pluginsGroup = MenuItem.CreateGroup(MainMenuProviderBase.PluginsGroupKey, _pluginsPlace.Text,
                    _pluginsPlace.Icon);
                RegisterGroup(pluginsGroup, _pluginsPlace.Owner);
                foreach (var group in _pluginGroups) pluginsGroup.Add(group);
                inserts.Add((_pluginsPlace, new[] { pluginsGroup }));
            }

            if (null != _topGroupsPlace && _topGroups.Count > 0) inserts.Add((_topGroupsPlace, _topGroups));

            // the builders only append, so the marked indexes hold; the later place first, so that the earlier holds too
            foreach (var insert in inserts
                .OrderByDescending(i => i.Place.Index)
                .ThenByDescending(i => i.Place.Order))
            {
                if (null == insert.Place.Parent) _topItems.InsertRange(insert.Place.Index, insert.Items);
                else insert.Place.Parent.Insert(insert.Place.Index, insert.Items);
            }

            SortPluginGroups();
        }

        /// <summary>
        /// Lets each of the tenant's plugins append its items to the app's groups open to plugins
        /// (<see cref="IPluginMenu.Extend"/>), after the app has built its menu: the plugins in the order of their
        /// labels in the current UI culture, each plugin's items in a group after a separator.
        /// </summary>
        /// <exception cref="InvalidOperationException">a plugin extends a group that does not exist or is not open to
        /// plugins</exception>
        internal void ApplyPluginExtensions()
        {
            var comparer = StringComparer.Create(CultureInfo.CurrentUICulture, true);
            foreach (var plugin in _plugins.OrderBy(p => LabelOf(p), comparer).ThenBy(p => p.Id, StringComparer.Ordinal))
                plugin.Menu.Extend(new PluginMenuExtender(this, PartOf(plugin)));
        }

        /// <summary>
        /// Gets a group of the app that is open to plugins.
        /// </summary>
        /// <exception cref="InvalidOperationException">there is no such group, or it is not open to plugins</exception>
        internal MenuItem GetOpenGroup(string key, string owner)
        {
            if (!_groups.TryGetValue(key, out var group)) throw new InvalidOperationException(
                $"The menu has no group with the key '{key}' for {owner} to extend.");
            if (!group.OpenToPlugins) throw new InvalidOperationException(
                $"The group '{key}' of {group.Owner} is not open to plugins; {owner} cannot extend it.");

            return group.Group;
        }

        internal IEnumerable<MenuItem> AllItems() => _topItems.SelectMany(i => new[] { i }.Concat(i.Descendants()));

        internal void TrimSeparators()
        {
            foreach (var item in _topItems) item.TrimSeparators();
        }

        internal void UpdateGroupStates()
        {
            foreach (var item in _topItems) item.UpdateGroupState();
        }


        /// <summary>
        /// Builds a group of a plugin, and keeps it if it has a use case item: checks its label then.
        /// </summary>
        /// <param name="plugin">the plugin</param>
        /// <param name="key">the group's key</param>
        /// <param name="textKey">the text key of the group's label</param>
        /// <param name="build">builds the group</param>
        /// <param name="fallback">the label if the text is missing (the plugin's display name, for its group in the
        /// plugins' group); null to throw instead</param>
        /// <returns>the group; null if it has no use case item</returns>
        private MenuItem BuildGroup(PluginAssembly plugin, string key, string textKey, Action<PluginMenuBuilder> build,
            string fallback = null)
        {
            var part = PartOf(plugin, key);
            Func<string> label = null;   // checked only for a group that is kept
            var group = MenuItem.CreateGroup(key, () => label(), plugin.Menu.Icon);

            RegisterGroup(group, part.Owner);
            build(new PluginMenuBuilder(this, group, part));

            if (group.Descendants().Any(i => i.ItemType == MenuItemType.UseCase))
            {
                label = null == fallback || !string.IsNullOrWhiteSpace(textKey)
                    ? part.Text(textKey, fallback)
                    : () => fallback;
                return group;
            }

            Unregister(key);
            return null;
        }

        private MenuPart PartOf(PluginAssembly plugin, string keyPrefix = null)
            => new MenuPart($"plugin {plugin.Id}", plugin.Menu.GetType(),
                _metadata, plugin.Id, plugin, keyPrefix: keyPrefix);

        /// <summary>
        /// Gets a plugin's label for ordering: its name's text, or its display name if there is none.
        /// </summary>
        private string LabelOf(PluginAssembly plugin)
        {
            if (string.IsNullOrWhiteSpace(plugin.Menu.PluginName)) return plugin.Name;
            try
            {
                return _metadata.GetMenuText(plugin.Menu.GetType(), plugin.Menu.PluginName) ?? plugin.Name;
            }
            catch (InvalidOperationException)
            {
                return plugin.Name;
            }
        }

        /// <summary>Forgets a plugin's group left out of the menu, with its subgroups.</summary>
        private void Unregister(string groupKey)
        {
            foreach (var key in _groups.Keys.Where(k => k == groupKey
                || k.StartsWith(groupKey + ".", StringComparison.Ordinal)).ToList()) _groups.Remove(key);
        }

        private void SortPluginGroups()
            => FindGroup(MainMenuProviderBase.PluginsGroupKey)?.SortItems(
                StringComparer.Create(CultureInfo.CurrentUICulture, true));

        /// <summary>A place the app has marked for the plugins' groups while building its menu.</summary>
        private sealed class Place
        {
            internal Place(MenuItem parent, int index, int order, Func<string> text, string icon, string owner)
            {
                Parent = parent;
                Index = index;
                Order = order;
                Text = text;
                Icon = icon;
                Owner = owner;
            }

            /// <summary>Gets the group of the place; null for the top level.</summary>
            internal MenuItem Parent { get; }
            /// <summary>Gets the index of the place among the items of its group when it was marked.</summary>
            internal int Index { get; }
            /// <summary>Gets the order in which the places were marked, for two at the same index.</summary>
            internal int Order { get; }
            internal Func<string> Text { get; }
            internal string Icon { get; }
            internal string Owner { get; }
        }
    }
}
