using System;
using System.Collections.Generic;
using A5Soft.CARMA.Application.IoC;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.ServiceResolution"/>: every service the IoC manager registered (<see cref="ServiceManifest"/>)
    /// resolves from the app's container: the singletons from the container, the scoped and transient ones in a scope
    /// of a made-up administrator (<see cref="ContainerProbe"/>); a tenant scoped one only where the test tenant has it.
    /// A service of several implementations is resolved as all of them. Over a container only.
    /// </summary>
    internal sealed class ServiceResolutionRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.ServiceResolution;

        protected override void Check(ApplicationConventionContext context)
        {
            var services = context.ServiceProvider;
            if (null == services) return;

            if (!(services.GetService(typeof(ServiceManifest)) is ServiceManifest manifest))
            {
                context.Report(this, services.GetType(), string.Empty, $"is not a container composed by " +
                    $"{nameof(IoCManagerBase)} (it has no list of the services registered), so nothing is resolved");
                return;
            }

            foreach (var entry in manifest.Entries)
                if (entry.Lifetime == ServiceLifetime.Singleton) Resolve(context, services, entry);

            try
            {
                ContainerProbe.InScope(services, (scoped, identity) =>
                {
                    var tenants = (TenantServiceMap)services.GetService(typeof(TenantServiceMap));
                    foreach (var entry in manifest.Entries)
                    {
                        if (entry.Lifetime == ServiceLifetime.Singleton) continue;
                        if (entry.IsTenantScoped && null != tenants && !tenants.IsAvailable(entry.ServiceType, identity))
                            continue;
                        Resolve(context, scoped, entry);
                    }
                });
            }
            catch (ContainerProbe.SetupException ex)
            {
                context.Report(this, services.GetType(), string.Empty, ex.Message);
            }
        }

        private void Resolve(ApplicationConventionContext context, IServiceProvider services, ServiceManifest.Entry entry)
        {
            var type = entry.AllowMultiple ? typeof(IEnumerable<>).MakeGenericType(entry.ServiceType) : entry.ServiceType;
            var lifetime = entry.Lifetime.ToString().ToLowerInvariant();
            try
            {
                if (null == services.GetService(type)) context.Report(this, entry.ServiceType, string.Empty,
                    $"is registered ({lifetime}), but the container does not resolve it");
            }
            catch (Exception ex)
            {
                context.Report(this, entry.ServiceType, string.Empty,
                    $"cannot be resolved ({lifetime}): {ContainerProbe.Describe(ex)}");
            }
        }
    }
}
