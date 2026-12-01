using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.QueryRowImmutable"/>: a query result item exposes no public setter: a row is replaced, never
    /// changed in place.
    /// </summary>
    internal sealed class QueryRowImmutableRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.QueryRowImmutable;

        public override ConventionScope Scope => ConventionScope.Both;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var type in context.QueryResultItemTypes)
                foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => null != p.GetSetMethod(false)))
                    context.Report(this, type, property, property.Name, "has a public setter: a row is replaced by a new one " +
                        "(e.g. made by a With... method), never changed in place");
        }
    }
}
