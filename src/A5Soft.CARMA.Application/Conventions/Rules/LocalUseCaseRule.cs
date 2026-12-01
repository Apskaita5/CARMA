using System.Linq;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.LocalUseCase"/>: a local use case takes no [RemoteMethod], so it is never called through
    /// the data portal. Security: also at startup.
    /// </summary>
    internal sealed class LocalUseCaseRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.LocalUseCase;

        public override ConventionScope Scope => ConventionScope.Both;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var localUseCase in context.LocalUseCases
                .Where(t => t.GetMethods().Any(m => m.IsDefined(typeof(RemoteMethodAttribute), false))))
                context.Report(this, localUseCase, string.Empty, "is a local use case, so it takes no [RemoteMethod]");
        }
    }
}
