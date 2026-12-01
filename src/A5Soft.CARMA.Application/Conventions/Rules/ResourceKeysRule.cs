using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.ResourceKeys"/>: every resource type an assembly declares
    /// (<see cref="DisplayResourcesAttribute"/>) is valid, and the texts every key of the assembly requires exist in
    /// every culture checked. A culture with satellite resources must have every entry translated; a culture without
    /// them is taken as the neutral language. A missing declaration is reported per type
    /// (<see cref="CarmaRules.DomainMetadata"/>). Over assemblies only (not a set of types), each in turn.
    /// </summary>
    internal sealed class ResourceKeysRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.ResourceKeys;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var assembly in context.Assemblies) Check(context, assembly);
        }

        private void Check(ApplicationConventionContext context, Assembly assembly)
        {
            var declarations = assembly.GetCustomAttributes<DisplayResourcesAttribute>().ToList();
            var configurationError = ResourceResolver.GetConfigurationError(assembly);
            if (declarations.Count > 0 && null != configurationError)
            {
                context.Report(this, declarations[0].ResourceType, string.Empty, configurationError);
                return;
            }

            var usages = ResourceKeyUsages.Of(context.MetadataTypes.Where(t => t.Assembly == assembly),
                context.EnumTypes.Where(t => t.Assembly == assembly));
            if (usages.Count < 1 || null != configurationError) return;

            foreach (var usage in usages)
                foreach (var culture in context.Cultures)
                    foreach (var member in usage.Required.Where(m => !ResourceResolver.IsDefined(assembly, usage.Key, m,
                        culture)))
                        context.Report(this, usage.Subject, usage.Member, usage.Path, $"resource " +
                            $"{ResourceResolver.ComposeKey(usage.Key, member)} is missing in culture '{culture.Name}'");
        }
    }
}
