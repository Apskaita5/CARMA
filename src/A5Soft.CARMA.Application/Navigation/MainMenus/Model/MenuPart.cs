using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Domain.Metadata;
using System;

namespace A5Soft.CARMA.Application.Navigation.MainMenus.Model
{
    /// <summary>
    /// A part of the menu: who builds it, and the type whose assembly holds its texts; for a plugin, its key prefix (the
    /// key of the group it builds) and the plugin, whose assemblies hold its own use cases.
    /// </summary>
    internal sealed class MenuPart
    {
        internal MenuPart(string owner, Type textOwner, IMetadataProvider metadata,
            string pluginId = null, PluginAssembly pluginAssembly = null, bool isApp = false,
            string keyPrefix = null)
        {
            Owner = owner;
            IsApp = isApp;
            TextOwner = textOwner ?? throw new ArgumentNullException(nameof(textOwner));
            Metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
            PluginId = pluginId;
            PluginAssembly = pluginAssembly;
            KeyPrefix = null == pluginId ? null : keyPrefix ?? MainMenuProviderBase.GetPluginGroupKey(pluginId);
        }


        internal string Owner { get; }

        /// <summary>Gets whether this is the app's part (<see cref="MainMenuProviderBase.Build"/>): only the app opens
        /// its groups to plugins.</summary>
        internal bool IsApp { get; }

        /// <summary>
        /// Gets the type building the part, whose assembly holds its texts (<see cref="IMetadataProvider.GetMenuText"/>):
        /// the app's menu provider, a plugin's menu, the GUI app's builder.
        /// </summary>
        internal Type TextOwner { get; }

        internal IMetadataProvider Metadata { get; }

        internal string PluginId { get; }

        /// <summary>Gets the plugin of a plugin's part; null for the app and the GUI app.</summary>
        internal PluginAssembly PluginAssembly { get; }

        /// <summary>Gets the prefix of the keys of a plugin's subgroups: the key of the plugin's group it builds, under
        /// the plugins' group (<see cref="MainMenuProviderBase.GetPluginGroupKey"/>) or at the top level
        /// (<see cref="MainMenuProviderBase.GetPluginTopGroupKey"/>); null for the app and the GUI app.</summary>
        internal string KeyPrefix { get; }


        /// <summary>
        /// Gets the key of a group this part creates: a plugin's keys are prefixed with the key of the group it builds,
        /// so that they cannot clash; the app and the GUI app may not use the plugins' keys.
        /// </summary>
        internal string GroupKey(string key)
        {
            key = RequiredKey(key, "key");

            if (null != KeyPrefix) return KeyPrefix + "." + key;

            if (IsPluginsKey(key))
                throw new ArgumentException($"The group key '{key}' is reserved for the plugins ({Owner}).", nameof(key));

            return key;
        }

        /// <summary>
        /// Gets a value indicating whether a key is the plugins' group key or the key of a group under it, or the key
        /// of a plugin's top level group (<see cref="MainMenuProviderBase.GetPluginTopGroupKey"/>) or of a group under
        /// it.
        /// </summary>
        internal static bool IsPluginsKey(string key)
            => key == MainMenuProviderBase.PluginsGroupKey
            || key.StartsWith(MainMenuProviderBase.PluginsGroupKey + ".", StringComparison.Ordinal)
            || key == MainMenuProviderBase.PluginTopGroupsKeyPrefix
            || key.StartsWith(MainMenuProviderBase.PluginTopGroupsKeyPrefix + ".", StringComparison.Ordinal);

        /// <summary>
        /// Gets the text of a key, resolved through the part's text owner (<see cref="IMetadataProvider.GetMenuText"/>),
        /// read in the current UI culture on every access; checks now that it exists.
        /// </summary>
        /// <param name="textKey">the key</param>
        /// <param name="fallback">the text if the entry is missing; null to throw instead</param>
        /// <exception cref="InvalidOperationException">the entry is missing (and there is no fallback); or the text
        /// owner's assembly declares no resources</exception>
        internal Func<string> Text(string textKey, string fallback = null)
        {
            textKey = RequiredKey(textKey, nameof(textKey));
            var owner = TextOwner;
            var metadata = Metadata;

            if (null == metadata.GetMenuText(owner, textKey))
            {
                if (null != fallback) return () => metadata.GetMenuText(owner, textKey) ?? fallback;
                throw new InvalidOperationException($"The menu text '{textKey}' is missing from the resources of " +
                    $"{owner.Assembly.GetName().Name} ({Owner}).");
            }

            return () => metadata.GetMenuText(owner, textKey);
        }

        /// <summary>
        /// Checks that a type is a use case interface, and the plugin's own for a plugin's part.
        /// </summary>
        internal void EnsureOwnUseCase(Type useCaseType, string parameterName)
        {
            EnsureUseCase(useCaseType, parameterName);
            if (null != PluginAssembly && !PluginAssembly.Owns(useCaseType.Assembly)) throw new ArgumentException(
                $"Plugin {PluginId} can only add its own use cases to the menu, not {useCaseType.FullName}.",
                parameterName);
        }

        /// <summary>
        /// Checks that a type is a use case interface, remote or local.
        /// </summary>
        internal static void EnsureUseCase(Type useCaseType, string parameterName)
        {
            if (null == useCaseType) throw new ArgumentNullException(parameterName);
            if (!useCaseType.IsInterface || !(useCaseType.IsDefined(typeof(UseCaseAttribute), false)
                || useCaseType.IsDefined(typeof(LocalUseCaseAttribute), false)))
                throw new ArgumentException($"{useCaseType.FullName} is not a use case interface (marked with " +
                    $"{nameof(UseCaseAttribute)} or {nameof(LocalUseCaseAttribute)}).", parameterName);
        }

        internal static string RequiredKey(string key, string parameterName)
            => string.IsNullOrWhiteSpace(key) ? throw new ArgumentNullException(parameterName) : key.Trim();
    }
}
