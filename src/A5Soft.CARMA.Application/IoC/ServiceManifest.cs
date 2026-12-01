using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Domain;

namespace A5Soft.CARMA.Application.IoC
{
    /// <summary>
    /// What <see cref="IoCManagerBase"/> registered, by the type each service is resolved as: for the conventions
    /// checking the app's container (<see cref="Domain.Conventions.CarmaRules.ServiceResolution"/>), as a container
    /// cannot list its registrations. Added to the container as a singleton.
    /// </summary>
    internal sealed class ServiceManifest
    {
        internal ServiceManifest(IEnumerable<ApplicationServiceInfo> services, IEnumerable<TenantServiceInfo> tenantServices)
        {
            var entries = new List<Entry>();
            var seen = new HashSet<Type>();

            foreach (var service in services)
            {
                var type = service.InterfaceType ?? service.ImplementationType;
                if (null == type || type.ContainsGenericParameters || !seen.Add(type)) continue;
                entries.Add(new Entry(type, service.Lifetime, false, service.AllowMultiple));
            }

            foreach (var service in tenantServices)
            {
                if (null == service.InterfaceType || !seen.Add(service.InterfaceType)) continue;
                entries.Add(new Entry(service.InterfaceType, service.Lifetime, true, false));
            }

            Entries = entries;
        }


        /// <summary>Gets the services registered, each type once.</summary>
        internal IReadOnlyList<Entry> Entries { get; }


        /// <summary>A service registered: the type it is resolved as, its lifetime.</summary>
        internal sealed class Entry
        {
            internal Entry(Type serviceType, ServiceLifetime lifetime, bool isTenantScoped, bool allowMultiple)
            {
                ServiceType = serviceType;
                Lifetime = lifetime;
                IsTenantScoped = isTenantScoped;
                AllowMultiple = allowMultiple;
            }

            /// <summary>Gets the type the service is resolved as: its interface, or its implementation.</summary>
            internal Type ServiceType { get; }

            /// <summary>Gets the lifetime.</summary>
            internal ServiceLifetime Lifetime { get; }

            /// <summary>Gets whether the implementation depends on the scope's tenant.</summary>
            internal bool IsTenantScoped { get; }

            /// <summary>Gets whether several implementations are registered (resolved as <c>IEnumerable&lt;T&gt;</c>).</summary>
            internal bool AllowMultiple { get; }
        }
    }
}
