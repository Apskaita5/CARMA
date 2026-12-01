using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.LookupShape"/>: every lookup the assembly declares (among its trusted wire types) can cross
    /// the data portal, at any depth (<see cref="DataPortalWalker"/>). Unit tests only: it builds Json contracts.
    /// </summary>
    internal sealed class LookupShapeRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.LookupShape;

        protected override void Check(ApplicationConventionContext context)
        {
            var resolver = new DataPortal.Protocol.DataPortalContractResolver();
            foreach (var lookup in context.LookupTypes)
                new DataPortalWalker(resolver, (member, path, message) => context.Report(this, lookup, member, path,
                    message)).ValidateValue(lookup, "lookup", false, null);
        }
    }
}
