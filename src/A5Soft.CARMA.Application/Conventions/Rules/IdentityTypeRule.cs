using System.Linq;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.IdentityType"/>: an identity type (deriving from <see cref="CarmaIdentity"/>) has a private
    /// [SerializationConstructor] and no writable field.
    /// </summary>
    internal sealed class IdentityTypeRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.IdentityType;

        public override ConventionScope Scope => ConventionScope.Both;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var identityType in context.IdentityTypes)
                foreach (var defect in CarmaIdentity.GetDefects(identityType))
                    context.Report(this, identityType, string.Empty, defect);
        }
    }
}
