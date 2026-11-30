using A5Soft.CARMA.Application.Navigation;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Application.IoC.Plugins
{
    /// <summary>
    /// A plugin loaded from the plugins folder (<see cref="IPluginsConfiguration"/>) or downloaded from the server
    /// (<see cref="Delivery.PluginDownloader"/>), with its identifier, folder, parts and UI companion.
    /// </summary>
    /// <remarks>
    /// A plugin's assemblies are its library, the parts the library declares (<see cref="PluginPartAttribute"/>) and
    /// its UI companion, and they are its own: no assembly belongs to two plugins, or to a plugin and the app
    /// (<see cref="PluginPartAttribute"/> tells why); the startup refuses a plugin that shares one.
    /// </remarks>
    public sealed class PluginAssembly
    {
        /// <summary>
        /// Creates a new plugin description.
        /// </summary>
        /// <param name="assembly">the plugin assembly, loaded by the app (<see cref="IoCManagerBase.LoadPlugin"/>)</param>
        /// <param name="folder">the plugin folder</param>
        /// <param name="uiAssembly">the plugin's UI companion for the app's UI (<see cref="IoCManagerBase.UiKey"/>),
        /// loaded by the app; null for none</param>
        /// <param name="parts">the parts the plugin assembly declares (<see cref="PluginPartAttribute"/>), loaded by
        /// the app; null for none</param>
        /// <exception cref="InvalidOperationException">the assembly has no <see cref="PluginIdAttribute"/>; or the parts
        /// are not exactly those it declares</exception>
        public PluginAssembly(Assembly assembly, string folder, Assembly uiAssembly = null,
            IEnumerable<Assembly> parts = null)
        {
            Assembly = assembly ?? throw new ArgumentNullException(nameof(assembly));
            if (string.IsNullOrWhiteSpace(folder)) throw new ArgumentNullException(nameof(folder));
            Folder = Path.GetFullPath(folder);
            var pluginId = assembly.GetCustomAttribute<PluginIdAttribute>() ?? throw new InvalidOperationException(
                $"Plugin {Folder} has no PluginId attribute: add [assembly: PluginId(\"id\", \"name\")], e.g. from the " +
                "plugin projects' Directory.Build.props.");
            Id = pluginId.Id;
            Name = pluginId.Name;
            UiAssembly = uiAssembly;

            Parts = (parts ?? Enumerable.Empty<Assembly>()).Where(p => null != p).Distinct().ToList();
            var declared = GetPartNames(assembly);
            var given = Parts.Select(p => p.GetName().Name).ToList();
            if (declared.Count != given.Count || declared.Any(n => !given.Contains(n, StringComparer.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"Plugin {Folder} declares the parts " +
                    $"{(declared.Count > 0 ? string.Join(", ", declared) : "(none)")}, but has " +
                    $"{(given.Count > 0 ? string.Join(", ", given) : "(none)")}.");
        }


        /// <summary>Gets the plugin assembly.</summary>
        public Assembly Assembly { get; }

        /// <summary>
        /// Gets the plugin's parts (<see cref="PluginPartAttribute"/>): its assemblies besides the library, scanned with
        /// it as one; empty for none.
        /// </summary>
        public IReadOnlyList<Assembly> Parts { get; }

        /// <summary>
        /// Gets the plugin's library and its parts: the assemblies scanned as the plugin (the UI companion aside).
        /// </summary>
        public IEnumerable<Assembly> Assemblies => new[] { Assembly }.Concat(Parts);

        /// <summary>
        /// Gets the plugin's UI companion for the app's UI (<see cref="IoCManagerBase.UiKey"/>), e.g. its Blazor
        /// components or WinForms forms; null for none. Scanned for services and forms like the plugin itself.
        /// </summary>
        public Assembly UiAssembly { get; }

        /// <summary>Gets the full path of the plugin folder; its unmanaged assembly paths are relative to it.</summary>
        public string Folder { get; }

        /// <summary>
        /// Gets the plugin identifier (<see cref="PluginIdAttribute"/>): the plugin's name in tenant assignments,
        /// identities and the plugin fingerprint.
        /// </summary>
        public string Id { get; }

        /// <summary>Gets the plugin's name for display in the GUI (<see cref="PluginIdAttribute.Name"/>).</summary>
        public string Name { get; }

        /// <summary>
        /// Gets the plugin's part of the main menu; null if it adds nothing to the menu. Set when the plugin is accepted,
        /// from its assembly scan.
        /// </summary>
        public IPluginMenu Menu { get; internal set; }

        /// <summary>
        /// Gets a value indicating whether an assembly is the plugin's own: its library, one of its parts or its UI
        /// companion.
        /// </summary>
        /// <param name="assembly">the assembly</param>
        public bool Owns(Assembly assembly)
            => null != assembly && (assembly == Assembly || assembly == UiAssembly || Parts.Contains(assembly));

        /// <summary>
        /// Gets the names of the parts a plugin library declares (<see cref="PluginPartAttribute"/>), without duplicates.
        /// </summary>
        /// <param name="library">the plugin library</param>
        public static IReadOnlyList<string> GetPartNames(Assembly library)
            => (library ?? throw new ArgumentNullException(nameof(library)))
                .GetCustomAttributes<PluginPartAttribute>().Select(a => a.AssemblyName)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();


        /// <inheritdoc />
        public override string ToString() => $"{Id} {Assembly.GetName().Version} ({Folder})";
    }
}
