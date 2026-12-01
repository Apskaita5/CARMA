using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.SingletonDependencies"/>: a singleton takes only singletons. A scoped or transient service it
    /// takes (directly, or through <c>IEnumerable&lt;T&gt;</c>, <c>Lazy&lt;T&gt;</c> or <c>Func&lt;T&gt;</c>) is
    /// created once and kept for the life of the app: one user's or tenant's service then serves everyone. Security:
    /// also at startup. Checks every public constructor of the singleton services and health checks implemented; a
    /// parameter whose type has no <see cref="ServiceAttribute"/> (e.g. an external service) is not checked, as its
    /// lifetime is not known here.
    /// </summary>
    internal sealed class SingletonDependenciesRule : ApplicationConventionRule
    {
        private static readonly HashSet<Type> Wrappers = new HashSet<Type>
            { typeof(IEnumerable<>), typeof(Lazy<>), typeof(Func<>) };


        public override string Name => CarmaRules.SingletonDependencies;

        public override ConventionScope Scope => ConventionScope.Both;

        protected override void Check(ApplicationConventionContext context)
        {
            var singletons = context.Services.Concat(context.HealthChecks)
                .Where(s => s.Lifetime == ServiceLifetime.Singleton && null == s.ImplementationInstance);

            foreach (var service in singletons)
                foreach (var constructor in service.ImplementationType.GetConstructors())
                    foreach (var parameter in constructor.GetParameters())
                    {
                        var type = parameter.ParameterType;
                        while (type.IsGenericType && Wrappers.Contains(type.GetGenericTypeDefinition()))
                            type = type.GetGenericArguments()[0];

                        var lifetime = type.GetCustomAttribute<ServiceAttribute>()?.Lifetime;
                        if (null != lifetime && lifetime != ServiceLifetime.Singleton)
                            context.Report(this, service.ImplementationType, constructor,
                                $"constructor parameter {parameter.Name}",
                                $"a singleton takes the {lifetime.Value.ToString().ToLowerInvariant()} service {type}, " +
                                "which is then kept for the life of the app");
                    }
        }
    }
}
