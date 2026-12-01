using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Application.IoC;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation.Actions;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.Actions"/>: every check of <see cref="ActionCatalog"/> over the assembly's declarations
    /// (with the row descriptions of the assemblies it references; a plugin, marked <see cref="PluginIdAttribute"/>, as a
    /// plugin), and <c>Confirm()</c> against the metadata. Only violations of the assembly's own declarations are
    /// reported. At startup the catalog itself checks every app and plugin. Over assemblies only (not a set of types),
    /// each in turn.
    /// </summary>
    internal sealed class ActionsRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.Actions;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var assembly in context.Assemblies)
            {
                var declarations = context.ActionDeclarationTypes.Where(t => t.Assembly == assembly).ToList();
                if (declarations.Count > 0) Check(context, assembly, declarations);
            }
        }

        private void Check(ApplicationConventionContext context, Assembly assembly, IReadOnlyList<Type> declarations)
        {
            var referenced = new List<Type>();
            foreach (var name in assembly.GetReferencedAssemblies())
            {
                Assembly reference;
                try
                {
                    reference = Assembly.Load(name);
                }
                catch (Exception)
                {
                    continue;   // not loadable here: its descriptions are not needed for this assembly's checks
                }

                if (reference.GetReferencedAssemblies().Any(r => r.Name == typeof(CarmaConventions).Assembly.GetName().Name))
                    referenced.AddRange(AssemblyScan.Of(reference).ActionDeclarationTypes.Where(IsRowDescription));
            }

            var isPlugin = assembly.IsDefined(typeof(PluginIdAttribute), false);
            var (catalog, found) = isPlugin
                ? ActionCatalog.Build(referenced, new[] { (new PluginAssembly(assembly, AppContext.BaseDirectory),
                    (IEnumerable<Type>)declarations) })
                : ActionCatalog.Build(declarations.Concat(referenced), null);

            context.Report(this, found.Concat(catalog.GetMetadataViolations(context.Metadata))
                .Where(v => v.Subject?.Assembly == assembly));
        }

        private static bool IsRowDescription(Type type)
        {
            for (var current = type.BaseType; null != current && current != typeof(object); current = current.BaseType)
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(RowDescription<>)) return true;
            return false;
        }
    }
}
