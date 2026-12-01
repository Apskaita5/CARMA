using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation.Forms;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.Forms"/>: no two forms of the assembly serve a use case as the same kind, and a form serves
    /// only use case interfaces (<see cref="FormRegistry"/>). At startup the registry itself checks every app and
    /// plugin. Over assemblies only (not a set of types), each in turn.
    /// </summary>
    internal sealed class FormsRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.Forms;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var assembly in context.Assemblies)
            {
                var forms = context.FormTypes.Where(t => t.Assembly == assembly).ToList();
                if (forms.Count < 1) continue;

                var (_, found) = assembly.IsDefined(typeof(PluginIdAttribute), false)
                    ? FormRegistry.Build(Type.EmptyTypes, new[] { (new PluginAssembly(assembly, AppContext.BaseDirectory),
                        (IEnumerable<Type>)forms) })
                    : FormRegistry.Build(forms, null);
                context.Report(this, found);
            }
        }
    }
}
