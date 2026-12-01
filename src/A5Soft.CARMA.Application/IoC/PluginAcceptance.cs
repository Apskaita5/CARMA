using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.IoC
{
    /// <summary>
    /// What a plugin must pass to be accepted by its host, beyond the startup rules: its parts, no identity type or user
    /// menu definition, no wire name the host or another plugin has, valid overrides of the host's services, at most one
    /// valid menu part, and a UI companion holding UI only. Used by <see cref="IoCManagerBase"/> at startup, and by the
    /// conventions checking a plugin against its host in the plugin's own unit tests
    /// (<see cref="CarmaRules.PluginAcceptance"/>).
    /// </summary>
    internal static class PluginAcceptance
    {
        /// <summary>
        /// Checks a plugin against the host's services and wire names, and adds its services and names to them.
        /// </summary>
        /// <param name="plugin">the plugin</param>
        /// <param name="scan">its scan (library and parts)</param>
        /// <param name="uiScan">the scan of its UI companion; null for none</param>
        /// <param name="composition">the services composed so far (the host's and the plugins' accepted before)</param>
        /// <param name="names">the wire names so far</param>
        /// <param name="buildConfiguration">the build configuration of the services</param>
        /// <param name="menu">the plugin's menu part; null if none, or not valid</param>
        /// <returns>the violations found; empty if the plugin is accepted</returns>
        internal static List<ConventionViolation> Check(PluginAssembly plugin, AssemblyScan scan, AssemblyScan uiScan,
            ServiceComposition composition, WireNames names, BuildConfiguration buildConfiguration, out IPluginMenu menu)
        {
            var violations = new List<ConventionViolation>();
            ValidateParts(plugin, violations);

            foreach (var identityType in scan.IdentityTypes) violations.Add(
                new ConventionViolation(identityType, string.Empty,
                "is an identity type: only the app declares one, never a plugin"));

            foreach (var definitionType in scan.UserMenuDefinitionTypes) violations.Add(
                new ConventionViolation(definitionType, string.Empty,
                "defines a user menu: only the app does; a plugin adds its items through IPluginMenu.ExtendUserMenu"));

            names.Merge(scan, (what, existing, type) => violations.Add(new ConventionViolation(type, string.Empty,
                $"has the same name as {existing.AssemblyQualifiedName}, so the data portal cannot tell them apart")));
            violations.AddRange(composition.Add(plugin, scan.GetServices(buildConfiguration)));

            menu = CreatePluginMenu(scan, violations);

            // the UI companion: services and forms only, as only the plugin's UI loads it
            if (null != uiScan)
            {
                ValidateUiCompanion(plugin, uiScan, violations);
                violations.AddRange(composition.Add(plugin, uiScan.GetServices(buildConfiguration)));
            }

            return violations;
        }

        /// <summary>
        /// The app's (and accepted plugins') services, with duplicates refused, then the framework defaults the
        /// app does not replace. Linear: duplicates are found through a dictionary.
        /// </summary>
        internal static List<ApplicationServiceInfo> Compose(IEnumerable<AssemblyScan> frameworkScans,
            IEnumerable<AssemblyScan> appScans, BuildConfiguration buildConfiguration)
        {
            var result = new List<ApplicationServiceInfo>();
            var singles = new Dictionary<(Type, bool), ApplicationServiceInfo>();
            var interfaces = new HashSet<Type>();

            foreach (var service in appScans.SelectMany(s => s.GetServices(buildConfiguration)))
            {
                if (!service.AllowMultiple)
                {
                    // the same rule as ApplicationServiceInfo.IsDuplicateFor: by interface, or by implementation
                    // for a service registered without one
                    var key = (service.InterfaceType ?? service.ImplementationType, null == service.InterfaceType);
                    if (singles.TryGetValue(key, out var duplicate)) throw new InvalidOperationException(
                        $"Service {(service.InterfaceType ?? service.ImplementationType).FullName} has more than one " +
                        $"default implementation: {duplicate.ImplementationType.FullName} and {service.ImplementationType.FullName}.");
                    singles.Add(key, service);
                }

                interfaces.Add(service.InterfaceType);
                result.Add(service);
            }

            foreach (var service in frameworkScans.SelectMany(s => s.GetServices(buildConfiguration)))
            {
                // a single service: the framework's default only where the app has none; a service with multiple
                // implementations (e.g. the data portal transports): the framework's are kept beside the app's
                if (service.AllowMultiple || null == service.InterfaceType || !interfaces.Contains(service.InterfaceType))
                    result.Add(service);
            }

            return result;
        }

        /// <summary>
        /// A plugin's parts are declared by its library only, and belong to it: a part declares no parts of its own, and
        /// names no other plugin.
        /// </summary>
        private static void ValidateParts(PluginAssembly plugin, List<ConventionViolation> violations)
        {
            foreach (var part in plugin.Parts)
            {
                if (PluginAssembly.GetPartNames(part).Count > 0) violations.Add(new ConventionViolation(
                    typeof(PluginPartAttribute), string.Empty,
                    $"part {part.GetName().Name} declares parts of its own: only the plugin library declares parts"));

                var id = part.GetCustomAttribute<PluginIdAttribute>()?.Id?.Trim();
                if (null != id && !string.Equals(id, plugin.Id, StringComparison.OrdinalIgnoreCase))
                    violations.Add(new ConventionViolation(typeof(PluginPartAttribute), string.Empty,
                        $"part {part.GetName().Name} has a PluginId naming plugin {id}, not {plugin.Id}"));
            }
        }

        /// <summary>
        /// A plugin's UI companion holds the plugin's UI (forms, pages, components) and services for it. Anything the
        /// other side of the data portal or another UI must know as well belongs in the plugin library, as only this
        /// UI loads the companion.
        /// </summary>
        private static void ValidateUiCompanion(PluginAssembly plugin, AssemblyScan scan,
            List<ConventionViolation> violations)
        {
            void Refuse(Type type, string what) => violations.Add(new ConventionViolation(type, string.Empty,
                $"is {what} in the UI companion {plugin.UiAssembly.GetName().Name}: it belongs in the plugin library"));

            var id = plugin.UiAssembly.GetCustomAttribute<PluginIdAttribute>()?.Id?.Trim();
            if (null != id && !string.Equals(id, plugin.Id, StringComparison.OrdinalIgnoreCase))
                violations.Add(new ConventionViolation(typeof(PluginIdAttribute), string.Empty,
                    $"of the UI companion {plugin.UiAssembly.GetName().Name} names plugin {id}, not {plugin.Id}"));

            foreach (var type in scan.RemoteServices.Values) Refuse(type, "a remote use case or service");
            foreach (var type in scan.ServiceImplementations.Select(s => s.InterfaceType)
                .Where(i => null != i && i.IsDefined(typeof(LocalUseCaseAttribute), false)).Distinct())
                Refuse(type, "a local use case");
            foreach (var type in scan.TrustedWireTypes.Values) Refuse(type, "a type crossing the data portal");
            foreach (var type in scan.IdentityTypes) Refuse(type, "an identity type");
            foreach (var type in scan.PermissionTypes) Refuse(type, "a permission");
            foreach (var type in scan.PluginMenuTypes) Refuse(type, "a menu part");
            foreach (var type in scan.AppEventTypes) Refuse(type, "an application event");
            foreach (var type in scan.ActionDeclarationTypes) Refuse(type, "an action declaration");
            foreach (var type in scan.UserMenuDefinitionTypes) Refuse(type, "a user menu definition");
        }

        /// <summary>
        /// Creates a plugin's part of the main menu from its scan: at most one <see cref="IPluginMenu"/>, with a public
        /// parameterless constructor.
        /// </summary>
        /// <returns>the menu part; null if the plugin has none, or it is not valid (added to the violations)</returns>
        private static IPluginMenu CreatePluginMenu(AssemblyScan scan, List<ConventionViolation> violations)
        {
            if (scan.PluginMenuTypes.Count < 1) return null;

            if (scan.PluginMenuTypes.Count > 1)
            {
                foreach (var type in scan.PluginMenuTypes) violations.Add(new ConventionViolation(type, string.Empty,
                    $"is one of {scan.PluginMenuTypes.Count} {nameof(IPluginMenu)} implementations: a plugin has at most one"));
                return null;
            }

            var menuType = scan.PluginMenuTypes[0];
            if (null == menuType.GetConstructor(Type.EmptyTypes))
            {
                violations.Add(new ConventionViolation(menuType, string.Empty,
                    "needs a public parameterless constructor: the framework creates it"));
                return null;
            }

            try
            {
                return (IPluginMenu)Activator.CreateInstance(menuType);
            }
            catch (TargetInvocationException ex)
            {
                violations.Add(new ConventionViolation(menuType, string.Empty,
                    $"cannot be created: its constructor throws {ex.InnerException?.GetType().Name}: {ex.InnerException?.Message}"));
                return null;
            }
        }
    }
}
