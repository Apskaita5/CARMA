using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.Background.Hosting;
using A5Soft.CARMA.Application.IoC.Plugins;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// Runs code in a scope of the app's container under a made-up administrator (<see cref="ProbeIdentity"/>), for the
    /// rules over a container: in a test tenant holding every plugin it can (a tenant based app), so that the tenant
    /// scoped services and the plugins' parts of the menus are included.
    /// </summary>
    internal static class ContainerProbe
    {
        /// <summary>The test tenant's identifier.</summary>
        internal const string TestTenant = "carma-conventions-test";


        /// <summary>
        /// Runs an action in a new scope of the container, under the made-up administrator.
        /// </summary>
        /// <param name="services">the app's container</param>
        /// <param name="action">the action: the scope's services, and its identity</param>
        /// <exception cref="SetupException">the container cannot create such a scope</exception>
        internal static void InScope(IServiceProvider services, Action<IServiceProvider, CarmaIdentity> action)
        {
            var factory = (IBackgroundScopeFactory)services.GetService(typeof(IBackgroundScopeFactory))
                ?? throw new SetupException($"has no {nameof(IBackgroundScopeFactory)}, which the checks create their " +
                    "scopes with: register the app's implementation");

            using (var scope = factory.CreateScope())
            {
                var authentication = (IAuthenticationStateProvider)scope.Services.GetService(
                    typeof(IAuthenticationStateProvider)) ?? throw new SetupException(
                    $"has no {nameof(IAuthenticationStateProvider)} in a scope");

                var identity = CreateIdentity(services);
                try
                {
                    authentication.InitializeAsync(identity, true).GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    throw new SetupException($"cannot set the identity of a scope: {Describe(ex)}");
                }

                action(scope.Services, authentication.Identity ?? identity);
            }
        }

        /// <summary>
        /// Creates the made-up administrator; for a tenant based app, in the test tenant, assigned every plugin but
        /// those exclusive with one assigned before (by identifier).
        /// </summary>
        internal static CarmaIdentity CreateIdentity(IServiceProvider services)
        {
            CarmaIdentity identity = new ProbeIdentity();

            var catalog = (PluginCatalog)services.GetService(typeof(PluginCatalog));
            if (null == catalog || !catalog.IsTenantBased) return identity;

            var exclusive = ((TenantServiceMap)services.GetService(typeof(TenantServiceMap)))?.Exclusive
                ?? (IReadOnlyList<ExclusivePlugins>)Array.Empty<ExclusivePlugins>();
            var assigned = new List<string>();
            foreach (var plugin in catalog.Plugins)
            {
                bool Is(string id) => string.Equals(id, plugin.Id, StringComparison.OrdinalIgnoreCase);
                bool Assigned(string id) => assigned.Contains(id, StringComparer.OrdinalIgnoreCase);
                if (!exclusive.Any(e => (Is(e.First) && Assigned(e.Second)) || (Is(e.Second) && Assigned(e.First))))
                    assigned.Add(plugin.Id);
            }

            return identity.WithSession(null, TestTenant, assigned, false);
        }

        /// <summary>Describes an exception by its innermost cause.</summary>
        internal static string Describe(Exception exception)
        {
            var cause = exception.GetBaseException();
            return $"{cause.GetType().Name}: {cause.Message}";
        }


        /// <summary>The container cannot create a scope for the checks.</summary>
        internal sealed class SetupException : Exception
        {
            internal SetupException(string message) : base(message) { }
        }
    }
}
