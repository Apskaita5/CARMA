using System;
using System.Collections.Generic;
using System.Linq;
using System.Resources;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.ResourceUsage"/>: no display text of the resources the assemblies declare
    /// (<see cref="DisplayResourcesAttribute"/>) is orphaned. An entry named as a key and a known member (e.g.
    /// <c>Client_Code_Name</c>) is reported (a warning) if no metadata attribute of the assemblies checked uses its key.
    /// Other entries are ignored: e.g. messages, and the main menu's texts (<c>{key}_MenuText</c>), whose keys only the
    /// menu building code knows (a missing one is found when the menu is built).
    /// </summary>
    /// <remarks>
    /// <para>The keys used are those of every assembly checked, so check every assembly of the app in one run
    /// (<see cref="CarmaConventions.Validate(IEnumerable{System.Reflection.Assembly}, ConventionOptions)"/>): checked
    /// alone, an assembly's resources are reported for the keys only the others use. The rule assumes one resource
    /// library per app: an app with several disables it (<see cref="ConventionOptions.Disabled"/>). A resource type
    /// cannot carry attributes, so it is excused per type in the options (<see cref="ConventionOptions.Suppress"/>).</para>
    /// <para>A plugin's resources are its own: for a plugin's assembly (<see cref="PluginIdAttribute"/>) only the
    /// resource types defined in the plugin's assemblies checked (its library and parts) are checked, not the host's
    /// it may fall back to.</para>
    /// </remarks>
    internal sealed class ResourceUsageRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.ResourceUsage;

        public override ConventionSeverity Severity => ConventionSeverity.Warning;

        protected override void Check(ApplicationConventionContext context)
        {
            var sources = new List<KeyValuePair<Type, ResourceManager>>();
            foreach (var assembly in context.Assemblies)
            {
                if (null != ResourceResolver.GetConfigurationError(assembly)) continue;   // ResourceKeys tells

                var declared = ResourceResolver.GetResourceSources(assembly).AsEnumerable();
                if (context.IsPlugin(assembly)) declared = declared.Where(s =>
                    context.Assemblies.Contains(s.Key.Assembly) && context.IsPlugin(s.Key.Assembly));

                sources.AddRange(declared.Where(s => sources.All(o => o.Key != s.Key)));
            }
            if (sources.Count < 1) return;

            var usedKeys = new HashSet<string>(ResourceKeyUsages.Of(context.MetadataTypes, context.EnumTypes)
                .Select(u => u.Key), StringComparer.Ordinal);

            foreach (var source in sources)
            {
                foreach (var entry in ResourceResolver.GetEntryNames(source.Value))
                {
                    var member = ResourceKeyUsages.KnownMembers.FirstOrDefault(m =>
                        entry.Length > m.Length + ResourceResolver.Separator.Length
                        && entry.EndsWith(ResourceResolver.Separator + m, StringComparison.Ordinal));
                    if (null == member) continue;

                    var key = entry.Substring(0, entry.Length - member.Length - ResourceResolver.Separator.Length);
                    if (!usedKeys.Contains(key)) context.Report(this, source.Key, entry,
                        $"is a text of key {key}, which no metadata attribute uses");
                }
            }
        }
    }
}
