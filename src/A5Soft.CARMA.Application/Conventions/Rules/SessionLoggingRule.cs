using System.Linq;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.SessionLogging"/>: a scoped or transient service (a use case among them) does not take the
    /// <see cref="ILogger"/> singleton alongside the scope's <see cref="IAuthenticationStateProvider"/> or an
    /// <see cref="IApplicationContext"/>, whose logger adds the session id to every entry. A warning.
    /// </summary>
    internal sealed class SessionLoggingRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.SessionLogging;

        public override ConventionSeverity Severity => ConventionSeverity.Warning;

        protected override void Check(ApplicationConventionContext context)
        {
            var scoped = context.Services
                .Where(s => s.Lifetime != ServiceLifetime.Singleton && null == s.ImplementationInstance)
                .Select(s => s.ImplementationType)
                .Distinct();

            foreach (var type in scoped)
                foreach (var constructor in type.GetConstructors())
                {
                    var parameters = constructor.GetParameters();
                    var logger = parameters.FirstOrDefault(p => p.ParameterType == typeof(ILogger));
                    if (null == logger) continue;

                    var scope = parameters.FirstOrDefault(p => typeof(IAuthenticationStateProvider)
                        .IsAssignableFrom(p.ParameterType) || typeof(IApplicationContext).IsAssignableFrom(p.ParameterType));
                    if (null != scope) context.Report(this, type, constructor, $"constructor parameter {logger.Name}",
                        $"takes the {nameof(ILogger)} singleton alongside {scope.ParameterType.Name} ({scope.Name}): log " +
                        $"through its {nameof(IAuthenticationStateProvider.Logger)}, which adds the session id");
                }
        }
    }
}
