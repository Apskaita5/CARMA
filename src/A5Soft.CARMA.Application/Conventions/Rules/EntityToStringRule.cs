using System.Linq;
using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.EntityToString"/>: every concrete entity, lookup, query result and query result item
    /// overrides <c>ToString()</c> (itself or through a base) with a short localized description of the entity, which
    /// the actions fill <c>{0}</c> of their texts with and the GUI shows.
    /// </summary>
    internal sealed class EntityToStringRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.EntityToString;

        public override ConventionScope Scope => ConventionScope.Both;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var type in context.DescribedTypes.Where(t => !EntityReferences.HasOwnToString(t)))
                context.Report(this, type, string.Empty, "does not override ToString(): it returns a short localized " +
                    "description of the entity, which the actions and the GUI show");
        }
    }
}
