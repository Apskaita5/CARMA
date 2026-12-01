using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using A5Soft.CARMA.Application.Authorization;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.DataPortal.Protocol;
using A5Soft.CARMA.Application.HealthChecks;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation;
using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Application.Navigation.Forms;
using A5Soft.CARMA.Application.Navigation.UserMenus;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Events;
using A5Soft.CARMA.Domain.IoC;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.IoC
{
    /// <summary>
    /// What the framework looks for in an assembly, found in a single pass over its types and kept for
    /// the life of the assembly: service implementations, associated health checks, and external services (for DI),
    /// remote service interfaces (for the data portal), lookup types (for the generic lookup allowlist),
    /// configuration types (for the app configuration), unmanaged assemblies (for loading) and the types subject to the
    /// domain metadata conventions (for <see cref="Conventions.CarmaConventions"/>).
    /// </summary>
    /// <remarks>
    /// <para>One scan serves <see cref="IoCManagerBase"/>, the app configuration and
    /// <see cref="Conventions.CarmaConventions"/>, so an assembly's types are enumerated once however
    /// many of them use it. An application with 10–20k use cases pays for it once.</para>
    /// <para>Scans are kept in a <see cref="ConditionalWeakTable{TKey,TValue}"/>, so a plugin assembly
    /// loaded into a collectible load context can still be unloaded.</para>
    /// </remarks>
    internal sealed class AssemblyScan
    {
        private static readonly ConditionalWeakTable<Assembly, AssemblyScan> Cache
            = new ConditionalWeakTable<Assembly, AssemblyScan>();
        private static readonly ConditionalWeakTable<Assembly, AssemblyScan> PluginCache
            = new ConditionalWeakTable<Assembly, AssemblyScan>();


        /// <summary>
        /// Scans types: default implementations, remote services, trusted wire types, health checks, configurations,
        /// permissions, identity types and the assembly dependencies.
        /// </summary>
        /// <param name="source">a description of what is scanned, for messages</param>
        /// <param name="types">the types to scan</param>
        /// <param name="forAssembly">whether the types are those of one assembly, which may declare its dependencies</param>
        private AssemblyScan(string source, IEnumerable<Type> types, bool forAssembly)
        {
            Source = source;
            Types = types.ToList();

            var implementations = new List<ApplicationServiceInfo>();
            var healthChecks = new List<ApplicationServiceInfo>();
            var configurations = new List<ApplicationServiceInfo>();
            var remoteServices = new Dictionary<string, Type>(StringComparer.Ordinal);
            var trustedWireTypes = new Dictionary<string, Type>(StringComparer.Ordinal);
            var permissionTypes = new List<Type>();
            var identityTypes = new List<Type>();
            var pluginMenuTypes = new List<Type>();
            var formTypes = new List<Type>();
            var actionDeclarationTypes = new List<Type>();
            var userMenuDefinitionTypes = new List<Type>();
            var appEventTypes = new List<Type>();
            var useCaseInterfaces = new List<Type>();
            var describedTypes = new List<Type>();
            var queryResultItemTypes = new List<Type>();
            var metadataTypes = new List<Type>();
            var enumTypes = new List<Type>();
            IAssemblyDependencies dependencies = null;

            foreach (var type in Types)
            {
                if (type.IsInterface && (type.IsDefined(typeof(UseCaseAttribute), false)
                    || type.IsDefined(typeof(LocalUseCaseAttribute), false))) useCaseInterfaces.Add(type);

                // domain metadata declarations (incl. abstract classes and interfaces, which declare inherited ones)
                if (type.IsEnum) enumTypes.Add(type);
                else if ((type.IsClass || type.IsInterface) && !type.ContainsGenericParameters
                    && DomainConventions.IsMetadataRelevant(type)) metadataTypes.Add(type);

                if (!type.IsClass || type.IsAbstract || type.ContainsGenericParameters) continue;

                ProcessDefaultServiceImplementation(type, implementations, remoteServices, trustedWireTypes, healthChecks);
                ProcessLookup(type, trustedWireTypes);
                if (IsDomainObject(type)) AddName(trustedWireTypes, type);
                ProcessConfiguration(type, configurations);

                if (typeof(Permission).IsAssignableFrom(type)) permissionTypes.Add(type);
                // the framework's anonymous identity is not an app's identity type
                if (typeof(CarmaIdentity).IsAssignableFrom(type) && type.Assembly != typeof(CarmaIdentity).Assembly)
                    identityTypes.Add(type);
                if (typeof(IPluginMenu).IsAssignableFrom(type)) pluginMenuTypes.Add(type);
                if (type.IsDefined(typeof(ServesUseCaseAttribute), false)) formTypes.Add(type);
                if (typeof(ActionDeclarationBase).IsAssignableFrom(type)) actionDeclarationTypes.Add(type);
                if (typeof(UserMenuDefinition).IsAssignableFrom(type)) userMenuDefinitionTypes.Add(type);
                if (typeof(IAppEvent).IsAssignableFrom(type)) appEventTypes.Add(type);
                if (DescribesEntity(type)) describedTypes.Add(type);
                if (typeof(QueryResultItemBase).IsAssignableFrom(type)) queryResultItemTypes.Add(type);

                // the framework's own merge of a plugin's dependencies is not a declaration
                if (forAssembly && typeof(IAssemblyDependencies).IsAssignableFrom(type) && type != typeof(MergedDependencies))
                {
                    if (null != dependencies) throw new InvalidOperationException(
                        $"Asssembly {source} defines more than one IAssemblyDependencies implementation" +
                        $" (see {type.FullName} and {dependencies.GetType().FullName}).");
                    dependencies = GetAssemblyDependencies(type);
                }
            }

            ServiceImplementations = implementations;
            HealthChecks = healthChecks;
            ExternalDependencies = dependencies;
            RemoteServices = remoteServices;
            TrustedWireTypes = trustedWireTypes;
            Configurations = configurations;
            PermissionTypes = permissionTypes;
            IdentityTypes = identityTypes;
            PluginMenuTypes = pluginMenuTypes;
            FormTypes = formTypes;
            ActionDeclarationTypes = actionDeclarationTypes;
            UserMenuDefinitionTypes = userMenuDefinitionTypes;
            AppEventTypes = appEventTypes;
            UseCaseInterfaces = useCaseInterfaces;
            DescribedTypes = describedTypes;
            QueryResultItemTypes = queryResultItemTypes;
            MetadataTypes = metadataTypes;
            EnumTypes = enumTypes;
        }

        /// <summary>
        /// Merges the scans of several assemblies into one: a plugin's library and its parts
        /// (<see cref="PluginPartAttribute"/>), scanned as one plugin.
        /// </summary>
        /// <param name="source">the source of the merged scan: the library's</param>
        /// <param name="scans">the scans to merge, the library's first</param>
        /// <exception cref="InvalidOperationException">two of the assemblies have types of the same wire name, or
        /// implement the same remote service</exception>
        private AssemblyScan(string source, IReadOnlyList<AssemblyScan> scans)
        {
            Source = source;
            Types = scans.SelectMany(s => s.Types).ToList();

            ServiceImplementations = scans.SelectMany(s => s.ServiceImplementations).ToList();
            HealthChecks = scans.SelectMany(s => s.HealthChecks).ToList();
            Configurations = scans.SelectMany(s => s.Configurations).ToList();
            PermissionTypes = scans.SelectMany(s => s.PermissionTypes).ToList();
            IdentityTypes = scans.SelectMany(s => s.IdentityTypes).ToList();
            PluginMenuTypes = scans.SelectMany(s => s.PluginMenuTypes).ToList();
            FormTypes = scans.SelectMany(s => s.FormTypes).ToList();
            ActionDeclarationTypes = scans.SelectMany(s => s.ActionDeclarationTypes).ToList();
            UserMenuDefinitionTypes = scans.SelectMany(s => s.UserMenuDefinitionTypes).ToList();
            AppEventTypes = scans.SelectMany(s => s.AppEventTypes).ToList();
            UseCaseInterfaces = scans.SelectMany(s => s.UseCaseInterfaces).ToList();
            DescribedTypes = scans.SelectMany(s => s.DescribedTypes).ToList();
            QueryResultItemTypes = scans.SelectMany(s => s.QueryResultItemTypes).ToList();
            MetadataTypes = scans.SelectMany(s => s.MetadataTypes).ToList();
            EnumTypes = scans.SelectMany(s => s.EnumTypes).ToList();

            RemoteServices = MergeNames(scans, s => s.RemoteServices, "remote service");
            TrustedWireTypes = MergeNames(scans, s => s.TrustedWireTypes, "wire type");

            var dependencies = scans.Select(s => s.ExternalDependencies)
                .Where(d => null != d)
                .ToList();
            ExternalDependencies = dependencies.Count < 2 ? dependencies.FirstOrDefault()
                : new MergedDependencies(dependencies);
        }


        #region Properties

        /// <summary>Gets a description of what was scanned, for messages.</summary>
        public string Source { get; }

        /// <summary>Gets every type scanned (for a plugin, its library's and its parts').</summary>
        public IReadOnlyList<Type> Types { get; }

        /// <summary>Gets the concrete classes marked with <see cref="DefaultServiceImplementationAttribute"/>.</summary>
        public IReadOnlyList<ApplicationServiceInfo> ServiceImplementations { get; }

        /// <summary>Gets the concrete classes deriving directly from <see cref="ConfigurationBase"/>.</summary>
        public IReadOnlyList<ApplicationServiceInfo> Configurations { get; }

        /// <summary>Gets the concrete classes for <see cref="IHealthCheck"/>.</summary>
        public IReadOnlyList<ApplicationServiceInfo> HealthChecks { get; }

        /// <summary>Gets the concrete permission types (deriving from <see cref="Permission"/>).</summary>
        public IReadOnlyList<Type> PermissionTypes { get; }

        /// <summary>Gets the concrete identity types (deriving from <see cref="CarmaIdentity"/>).</summary>
        public IReadOnlyList<Type> IdentityTypes { get; }

        /// <summary>
        /// Gets the concrete classes implementing <see cref="IPluginMenu"/>: a plugin's part of the main menu. A plugin
        /// may have one; the app and the framework none.
        /// </summary>
        public IReadOnlyList<Type> PluginMenuTypes { get; }

        /// <summary>
        /// Gets the concrete classes marked <see cref="ServesUseCaseAttribute"/>: the GUI's forms and pages, for the
        /// <see cref="Navigation.Forms.FormRegistry"/>.
        /// </summary>
        public IReadOnlyList<Type> FormTypes { get; }

        /// <summary>
        /// Gets the concrete action declarations (deriving from <see cref="ActionDeclarationBase"/>), for the
        /// <see cref="Navigation.Actions.ActionCatalog"/>.
        /// </summary>
        public IReadOnlyList<Type> ActionDeclarationTypes { get; }

        /// <summary>
        /// Gets the concrete user menu definitions (deriving from <see cref="UserMenuDefinition"/>), for the
        /// <see cref="Navigation.UserMenus.Model.UserMenuCatalog"/>.
        /// </summary>
        public IReadOnlyList<Type> UserMenuDefinitionTypes { get; }

        /// <summary>
        /// Gets the concrete application event types (implementing <see cref="IAppEvent"/>), for the background work
        /// registry.
        /// </summary>
        public IReadOnlyList<Type> AppEventTypes { get; }

        /// <summary>
        /// Gets the use case interfaces declared (marked <see cref="UseCaseAttribute"/> or
        /// <see cref="LocalUseCaseAttribute"/>), implemented here or not: their metadata texts are checked by the
        /// conventions.
        /// </summary>
        public IReadOnlyList<Type> UseCaseInterfaces { get; }

        /// <summary>
        /// Gets the concrete classes that describe an entity to the user with <c>ToString()</c>: deriving from
        /// <see cref="EntityQueryResultBase{T}"/>, <see cref="EntityQueryResultItemBase{T}"/>,
        /// <see cref="DomainEntity{T}"/> or <see cref="LookupBase{T}"/>.
        /// </summary>
        public IReadOnlyList<Type> DescribedTypes { get; }

        /// <summary>
        /// Gets the concrete query result items (deriving from <see cref="QueryResultItemBase"/>): rows, replaced and
        /// never changed in place.
        /// </summary>
        public IReadOnlyList<Type> QueryResultItemTypes { get; }

        /// <summary>
        /// Gets the closed classes and interfaces (abstract ones included) subject to the domain metadata conventions
        /// (<see cref="DomainConventions.IsMetadataRelevant"/>): domain objects, query results and types carrying
        /// metadata attributes.
        /// </summary>
        public IReadOnlyList<Type> MetadataTypes { get; }

        /// <summary>
        /// Gets the enum types.
        /// </summary>
        public IReadOnlyList<Type> EnumTypes { get; }

        /// <summary>Gets the project assembly dependencies if declared by a <see cref="IAssemblyDependencies"/> implementation.</summary>
        public IAssemblyDependencies ExternalDependencies { get; }

        /// <summary>
        /// Gets the remote service interfaces (marked with <see cref="RemoteServiceAttribute"/>, use cases included)
        /// implemented here, by their wire names. An interface without an implementation cannot be invoked, so it
        /// is not here.
        /// </summary>
        public IReadOnlyDictionary<string, Type> RemoteServices { get; }

        /// <summary>
        /// Gets the types found here that are trusted to move by wire, by their wire names: every implementation of
        /// a remote service, every concrete domain object (deriving from <see cref="DomainObject{T}"/>, entities
        /// included), every lookup type and its entity type (which may be declared in another assembly).
        /// See <see cref="DataPortal.Protocol.RemoteUseCaseRegistry.TrustedWireTypes"/>.
        /// </summary>
        public IReadOnlyDictionary<string, Type> TrustedWireTypes { get; }

        #endregion

        #region Public IoC Build Methods

        /// <summary>
        /// Gets the services found, for the build configuration given: the default implementations, 
        /// associated health checks and the external services.
        /// </summary>
        public IEnumerable<ApplicationServiceInfo> GetServices(BuildConfiguration forBuildConfiguration)
        {
            foreach (var implementation in ServiceImplementations)
            {
                if (implementation.ForBuildConfiguration.Serves(forBuildConfiguration))
                    yield return implementation;
            }

            foreach (var healthCheck in HealthChecks)
            {
                if (healthCheck.ForBuildConfiguration.Serves(forBuildConfiguration))
                    yield return healthCheck;
            }

            if (null != ExternalDependencies?.ExternalServices)
            {
                foreach (var descriptor in ExternalDependencies.ExternalServices)
                {
                    if (descriptor.ForBuildConfiguration.Serves(forBuildConfiguration))
                        yield return new ApplicationServiceInfo(descriptor);
                }
            }
        }

        /// <summary>
        /// Gets the configuration types found for the build configuration given.
        /// </summary>
        public IEnumerable<ApplicationServiceInfo> GetConfigurations(BuildConfiguration forBuildConfiguration)
            => Configurations.Where(t => t.ForBuildConfiguration.Serves(forBuildConfiguration));

        #endregion

        #region Factory Methods

        /// <summary>
        /// Gets the scan of an assembly, scanning it on first use.
        /// </summary>
        /// <exception cref="InvalidOperationException">some types of the assembly cannot be loaded, e.g. a
        /// dependency is missing; the message lists the loader errors</exception>
        public static AssemblyScan Of(Assembly assembly)
        {
            if (null == assembly) throw new ArgumentNullException(nameof(assembly));

            return Cache.GetValue(assembly, a => new AssemblyScan(a.FullName, GetTypes(a), true));
        }

        /// <summary>
        /// Gets the scan of a plugin: its library and its parts (<see cref="PluginAssembly.Parts"/>) as one, under the
        /// library's name (<see cref="Source"/>); the library's own scan if it has no parts. The UI companion is scanned
        /// on its own.
        /// </summary>
        /// <exception cref="InvalidOperationException">some types cannot be loaded; or two of the assemblies have
        /// types of the same wire name, or implement the same remote service</exception>
        public static AssemblyScan Of(PluginAssembly plugin)
        {
            if (null == plugin) throw new ArgumentNullException(nameof(plugin));
            if (plugin.Parts.Count < 1) return Of(plugin.Assembly);

            return PluginCache.GetValue(plugin.Assembly, a => new AssemblyScan(a.FullName,
                plugin.Assemblies.Select(Of).ToList()));
        }

        /// <summary>
        /// Gets the scan of several assemblies checked together by the conventions, as one: the assembly's own scan for
        /// a single one; otherwise their scans merged, not cached.
        /// </summary>
        /// <exception cref="InvalidOperationException">some types cannot be loaded; or two of the assemblies have
        /// types of the same wire name, or implement the same remote service</exception>
        internal static AssemblyScan Of(IReadOnlyList<Assembly> assemblies)
        {
            if (null == assemblies) throw new ArgumentNullException(nameof(assemblies));
            if (assemblies.Count == 1) return Of(assemblies[0]);

            return new AssemblyScan(string.Join(", ", assemblies.Select(a => a.GetName().Name)),
                assemblies.Select(Of).ToList());
        }

        /// <summary>
        /// Scans the types given, as if they were an assembly; not cached. For tests.
        /// </summary>
        internal static AssemblyScan Of(IEnumerable<Type> types, string source = "types")
            => new AssemblyScan(source, types ?? throw new ArgumentNullException(nameof(types)), false);

        #endregion

        #region Helper Methods

        /// <summary>
        /// Gets the entity type T of a class deriving from <see cref="LookupBase{T}"/>; null for any other type.
        /// </summary>
        internal static Type GetLookupEntityType(Type type)
        {
            for (var current = type; null != current && current != typeof(object); current = current.BaseType)
            {
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(LookupBase<>))
                    return current.GetGenericArguments()[0];
            }

            return null;
        }

        /// <summary>
        /// Gets a value indicating whether a type derives from <see cref="DomainObject{T}"/> (entities included).
        /// </summary>
        private static bool IsDomainObject(Type type)
        {
            for (var current = type?.BaseType; null != current && current != typeof(object); current = current.BaseType)
            {
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(DomainObject<>)) return true;
            }

            return false;
        }

        /// <summary>
        /// Gets whether a type derives from one of the generic bases that describe an entity to the user.
        /// </summary>
        private static bool DescribesEntity(Type type)
        {
            for (var current = type.BaseType; null != current && current != typeof(object); current = current.BaseType)
            {
                if (!current.IsGenericType) continue;
                var definition = current.GetGenericTypeDefinition();
                if (definition == typeof(EntityQueryResultBase<>) || definition == typeof(EntityQueryResultItemBase<>)
                    || definition == typeof(DomainEntity<>) || definition == typeof(LookupBase<>)) return true;
            }

            return false;
        }

        private void ProcessDefaultServiceImplementation(Type type,
            List<ApplicationServiceInfo> serviceImplementations, Dictionary<string, Type> remoteServices,
            Dictionary<string, Type> trustedWireTypes, List<ApplicationServiceInfo> healthChecks)
        {
            if (!type.IsDefined(typeof(DefaultServiceImplementationAttribute), false)) return;

            var serviceInfo = new ApplicationServiceInfo(type);
            serviceImplementations.Add(serviceInfo);

            if (serviceInfo.IsRemote)
            {
                // the interface routes calls; only the implementation may be named as data (a lookup requester)
                AddName(remoteServices, serviceInfo.InterfaceType);
                AddName(trustedWireTypes, type);
            }

            var healthCheckAttr = type.GetCustomAttribute<WithHealthCheckAttribute>();

            if (null == healthCheckAttr) return;

            healthChecks.Add(new ApplicationServiceInfo(typeof(IHealthCheck),
                healthCheckAttr.HealthCheckType, ServiceLifetime.Singleton,
                true, serviceInfo.ForBuildConfiguration));
        }

        private static void ProcessLookup(Type type, Dictionary<string, Type> trustedWireTypes)
        {
            var entityType = GetLookupEntityType(type);
            if (null == entityType) return;

            AddName(trustedWireTypes, type);
            AddName(trustedWireTypes, entityType);
        }

        /// <summary>
        /// Adds a type by its wire name; the same type again does nothing.
        /// </summary>
        /// <exception cref="InvalidOperationException">another type has the same wire name (possible only for
        /// entity types from two different assemblies)</exception>
        private static void AddName(Dictionary<string, Type> into, Type type)
        {
            var name = RemoteUseCaseDescriptor.GetName(type);
            if (into.TryGetValue(name, out var existing))
            {
                if (existing != type) throw new InvalidOperationException(
                    $"Types {existing.AssemblyQualifiedName} and {type.AssemblyQualifiedName} have the same name, " +
                    "so the data portal cannot tell them apart.");
                return;
            }

            into.Add(name, type);
        }

        private void ProcessConfiguration(Type type, List<ApplicationServiceInfo> configurations)
        {
            if (type.BaseType != typeof(ConfigurationBase)) return;

            ConfigurationBase configuration;
            try
            {
                configuration = (ConfigurationBase)Activator.CreateInstance(type);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to instantiate ConfigurationBase" +
                    $" implementation of type {type.FullName}.", ex);
            }

            configurations.Add(new ApplicationServiceInfo(configuration.InterfaceType, type,
                ServiceLifetime.Singleton, false, configuration.ForBuildConfiguration));
        }

        private static IReadOnlyDictionary<string, Type> MergeNames(IEnumerable<AssemblyScan> scans,
            Func<AssemblyScan, IReadOnlyDictionary<string, Type>> names, string what)
        {
            var result = new Dictionary<string, Type>(StringComparer.Ordinal);
            foreach (var scan in scans)
                foreach (var pair in names(scan))
                {
                    if (!result.TryGetValue(pair.Key, out var existing)) result.Add(pair.Key, pair.Value);
                    else if (existing != pair.Value) throw new InvalidOperationException(
                        $"{pair.Value.AssemblyQualifiedName} has the same {what} name as {existing.AssemblyQualifiedName}" +
                        ", so the data portal cannot tell them apart.");
                }

            return result;
        }

        private IAssemblyDependencies GetAssemblyDependencies(Type type)
        {
            try
            {
                return (IAssemblyDependencies)Activator.CreateInstance(type, true);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to instantiate IAssemblyDependencies" +
                    $" implementation of type {type.FullName}.", ex);
            }
        }

        private static Type[] GetTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                var errors = ex.LoaderExceptions.Where(e => null != e).Select(e => e.Message).Distinct().Take(10);
                throw new InvalidOperationException(
                    $"Assembly {assembly.FullName} cannot be scanned, some of its types cannot be loaded: " +
                    string.Join("; ", errors), ex);
            }
        }


        /// <summary>The dependencies of several assemblies, declared one per assembly, as one.</summary>
        private sealed class MergedDependencies : IAssemblyDependencies
        {
            internal MergedDependencies(IReadOnlyList<IAssemblyDependencies> dependencies)
            {
                ExternalServices = dependencies.SelectMany(d => d.ExternalServices
                    ?? (IEnumerable<ExternalServiceDescriptor>)Array.Empty<ExternalServiceDescriptor>()).ToList();
                UnmanagedAssemblies = dependencies.SelectMany(d => d.UnmanagedAssemblies
                    ?? (IEnumerable<UnmanagedAssemblyDescriptor>)Array.Empty<UnmanagedAssemblyDescriptor>()).ToList();
            }

            public IReadOnlyCollection<ExternalServiceDescriptor> ExternalServices { get; }

            public IReadOnlyCollection<UnmanagedAssemblyDescriptor> UnmanagedAssemblies { get; }
        }

        #endregion
    }
}
