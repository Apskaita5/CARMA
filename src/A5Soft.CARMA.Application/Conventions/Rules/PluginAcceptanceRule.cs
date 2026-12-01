using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Application.IoC;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation;
using A5Soft.CARMA.Application.Navigation.Actions;
using A5Soft.CARMA.Application.Navigation.Forms;
using A5Soft.CARMA.Application.Navigation.UserMenus.Model;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.PluginAcceptance"/>: the plugin of the run (a library marked <see cref="PluginIdAttribute"/>,
    /// with the parts it declares, among the assemblies checked) passes what its host checks at startup beyond the
    /// startup rules (<see cref="PluginAcceptance"/>), against the host's assemblies and the framework's, in both build
    /// configurations; and its forms, actions and user menu items build with the host's. Only for a run checking a plugin
    /// as its host's (<see cref="ConventionOptions.AsPlugin"/>); its UI companion is not checked.
    /// </summary>
    internal sealed class PluginAcceptanceRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.PluginAcceptance;

        protected override void Check(ApplicationConventionContext context)
        {
            var host = context.Options.Host;
            if (host.Count < 1) return;

            var libraries = context.Assemblies.Where(a => a.IsDefined(typeof(PluginIdAttribute), false)
                && !context.Assemblies.Any(o => o != a && PluginAssembly.GetPartNames(o)
                    .Contains(a.GetName().Name, StringComparer.OrdinalIgnoreCase)))
                .ToList();
            if (libraries.Count < 1)
            {
                context.Report(this, typeof(ConventionOptions), string.Empty, "the run checks a plugin as its host's " +
                    "(AsPlugin), but no assembly checked is a plugin library (marked with [PluginId])");
                return;
            }

            var frameworkScans = new[] { typeof(IDomainObject).Assembly, typeof(IoCManagerBase).Assembly }
                .Distinct().Select(AssemblyScan.Of).ToList();
            var hostScans = host.Where(a => !frameworkScans.Any(f => f.Source == a.FullName)).Distinct()
                .Select(AssemblyScan.Of).ToList();

            foreach (var library in libraries) Check(context, library, frameworkScans, hostScans);
        }

        private void Check(ApplicationConventionContext context, Assembly library, List<AssemblyScan> frameworkScans,
            List<AssemblyScan> hostScans)
        {
            var partNames = PluginAssembly.GetPartNames(library);
            var parts = context.Assemblies.Where(a => partNames.Contains(a.GetName().Name, StringComparer.OrdinalIgnoreCase));
            var folder = string.IsNullOrEmpty(library.Location) ? AppContext.BaseDirectory
                : Path.GetDirectoryName(library.Location) ?? AppContext.BaseDirectory;

            PluginAssembly plugin;
            AssemblyScan scan;
            try
            {
                plugin = new PluginAssembly(library, folder, null, parts);
                scan = AssemblyScan.Of(plugin);
            }
            catch (InvalidOperationException ex)
            {
                context.Report(this, typeof(PluginIdAttribute), string.Empty, $"plugin {library.GetName().Name}: {ex.Message}");
                return;
            }

            var violations = new List<ConventionViolation>();
            IPluginMenu menu = null;
            foreach (var build in new[] { BuildConfiguration.Server, BuildConfiguration.Client })
            {
                ServiceComposition composition;
                try
                {
                    composition = new ServiceComposition(PluginAcceptance.Compose(frameworkScans, hostScans, build));
                }
                catch (InvalidOperationException ex)
                {
                    context.Report(this, typeof(ConventionOptions), string.Empty,
                        $"the host's services cannot be composed ({build}): {ex.Message}");
                    return;
                }

                var names = new WireNames();
                foreach (var hostScan in frameworkScans.Concat(hostScans)) names.Merge(hostScan, (what, existing, type) => { });

                violations.AddRange(PluginAcceptance.Check(plugin, scan, null, composition, names, build, out menu));
            }
            plugin.Menu = menu;

            // the catalogs, as the host builds them with the plugin; only the plugin's own violations
            bool Own(ConventionViolation v) => null == v.Subject || plugin.Owns(v.Subject.Assembly);
            violations.AddRange(FormRegistry.Build(hostScans.SelectMany(s => s.FormTypes),
                new[] { (plugin, (IEnumerable<Type>)scan.FormTypes) }).Violations.Where(Own));
            violations.AddRange(ActionCatalog.Build(hostScans.SelectMany(s => s.ActionDeclarationTypes),
                new[] { (plugin, (IEnumerable<Type>)scan.ActionDeclarationTypes) }).Violations.Where(Own));
            if (null != menu) violations.AddRange(UserMenuCatalog.Build(hostScans.SelectMany(s => s.UserMenuDefinitionTypes),
                new[] { plugin }).Violations.Where(Own));

            context.Report(this, violations.GroupBy(v => v.ToString()).Select(g => g.First()));
        }
    }
}
