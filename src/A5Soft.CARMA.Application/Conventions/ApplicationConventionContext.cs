using A5Soft.CARMA.Application.IoC;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Application.Conventions
{
    /// <summary>
    /// What an application convention rule checks (<see cref="ApplicationConventionRule"/>): besides the types of the
    /// domain context, what the framework finds in the same scan: services, use cases, wire types, lookups, rows,
    /// permissions, actions, forms and events; and, where the run has one, the app's instances (e.g. its exception
    /// factory).
    /// </summary>
    /// <remarks>
    /// The lists are computed once per scan and shared by every rule; a rule never scans the assemblies again. Several
    /// assemblies checked together are scanned as one.
    /// </remarks>
    public sealed class ApplicationConventionContext : ConventionContext
    {
        private readonly IReadOnlyList<Type> _remoteUseCases;
        private readonly IExceptionFactory _exceptionFactory;
        private IReadOnlyList<Type> _localUseCases;
        private IReadOnlyList<Type> _lookupTypes;


        internal ApplicationConventionContext(AssemblyScan scan, IReadOnlyList<Assembly> assemblies,
            PluginAssembly plugin, ConventionOptions options, ConventionScope scope,
            IReadOnlyList<Type> remoteUseCases = null, IServiceProvider serviceProvider = null,
            IExceptionFactory exceptionFactory = null)
            : base(assemblies, scan.Types, scan.MetadataTypes, scan.EnumTypes, options, scope)
        {
            Scan = scan;
            Plugin = plugin;
            ServiceProvider = serviceProvider;
            _remoteUseCases = remoteUseCases;
            _exceptionFactory = exceptionFactory;
        }


        /// <summary>Gets the scan the context is made of.</summary>
        internal AssemblyScan Scan { get; }

        /// <summary>
        /// Gets the plugin checked at startup (<see cref="ConventionScope.Startup"/>); null in unit tests and for the
        /// app.
        /// </summary>
        public PluginAssembly Plugin { get; }

        /// <summary>
        /// Gets the app's services, for the rules over instances (e.g. <see cref="CarmaRules.ExceptionFactory"/>); null
        /// for a run by reflection only, where such rules check nothing.
        /// </summary>
        public IServiceProvider ServiceProvider { get; }

        /// <summary>
        /// Gets the app's exception factory: the one given to the run, or the service provider's; null if none.
        /// </summary>
        public IExceptionFactory ExceptionFactory
            => _exceptionFactory ?? (IExceptionFactory)ServiceProvider?.GetService(typeof(IExceptionFactory));

        /// <summary>Gets the services implemented (<see cref="Domain.DefaultServiceImplementationAttribute"/>).</summary>
        public IReadOnlyList<ApplicationServiceInfo> Services => Scan.ServiceImplementations;

        /// <summary>Gets the health checks implemented.</summary>
        public IReadOnlyList<ApplicationServiceInfo> HealthChecks => Scan.HealthChecks;

        /// <summary>
        /// Gets the use case interfaces declared (marked <see cref="UseCaseAttribute"/> or
        /// <see cref="LocalUseCaseAttribute"/>), implemented here or not.
        /// </summary>
        public IReadOnlyList<Type> UseCaseInterfaces => Scan.UseCaseInterfaces;

        /// <summary>Gets the local use cases implemented (<see cref="LocalUseCaseAttribute"/>).</summary>
        public IReadOnlyList<Type> LocalUseCases => _localUseCases ?? (_localUseCases = Scan.ServiceImplementations
            .Select(s => s.InterfaceType)
            .Where(i => null != i && i.IsDefined(typeof(LocalUseCaseAttribute), false))
            .Distinct()
            .ToList());

        /// <summary>Gets the remote services implemented, by wire name: the use cases callable through the data portal.</summary>
        public IReadOnlyDictionary<string, Type> RemoteServices => Scan.RemoteServices;

        /// <summary>
        /// Gets the remote use case interfaces checked: those implemented (<see cref="RemoteServices"/>), or the one use
        /// case of <see cref="CarmaConventions.Validate(Type, ConventionOptions)"/>.
        /// </summary>
        public IReadOnlyList<Type> RemoteUseCases => _remoteUseCases ?? Scan.RemoteServices.Values.ToList();

        /// <summary>Gets the types trusted to cross the data portal, by wire name: lookups, their entities, domain objects.</summary>
        public IReadOnlyDictionary<string, Type> TrustedWireTypes => Scan.TrustedWireTypes;

        /// <summary>Gets the lookup types (among <see cref="TrustedWireTypes"/>).</summary>
        public IReadOnlyList<Type> LookupTypes => _lookupTypes ?? (_lookupTypes = Scan.TrustedWireTypes.Values
            .Where(DomainTypes.IsLookup)
            .ToList());

        /// <summary>Gets the entity types described by ToString() (entities, lookups, query results and items).</summary>
        public IReadOnlyList<Type> DescribedTypes => Scan.DescribedTypes;

        /// <summary>Gets the query result item types (rows).</summary>
        public IReadOnlyList<Type> QueryResultItemTypes => Scan.QueryResultItemTypes;

        /// <summary>Gets the permission types.</summary>
        public IReadOnlyList<Type> PermissionTypes => Scan.PermissionTypes;

        /// <summary>Gets the identity types (deriving from <see cref="Authorization.Identity.CarmaIdentity"/>).</summary>
        public IReadOnlyList<Type> IdentityTypes => Scan.IdentityTypes;

        /// <summary>Gets the action declaration types.</summary>
        public IReadOnlyList<Type> ActionDeclarationTypes => Scan.ActionDeclarationTypes;

        /// <summary>Gets the form types (marked <see cref="Navigation.Forms.ServesUseCaseAttribute"/>).</summary>
        public IReadOnlyList<Type> FormTypes => Scan.FormTypes;

        /// <summary>Gets the user menu definition types.</summary>
        public IReadOnlyList<Type> UserMenuDefinitionTypes => Scan.UserMenuDefinitionTypes;

        /// <summary>Gets the application event types.</summary>
        public IReadOnlyList<Type> AppEventTypes => Scan.AppEventTypes;


        /// <summary>
        /// Gets whether an assembly is a plugin's: the plugin checked at startup (its library or a part), or an
        /// assembly marked with a plugin's id (<see cref="PluginIdAttribute"/>; a library and its parts are).
        /// </summary>
        /// <param name="assembly">the assembly</param>
        protected override bool IsPluginAssembly(Assembly assembly)
            => (Plugin?.Owns(assembly) ?? false) || assembly.IsDefined(typeof(PluginIdAttribute), false);


        /// <summary>
        /// Creates a context over the types of an assembly, as in unit tests.
        /// </summary>
        /// <param name="assembly">the assembly</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        /// <exception cref="InvalidOperationException">some types of the assembly cannot be loaded</exception>
        public static new ApplicationConventionContext For(Assembly assembly, ConventionOptions options = null)
        {
            if (null == assembly) throw new ArgumentNullException(nameof(assembly));
            return For(new[] { assembly }, options);
        }

        /// <summary>
        /// Creates a context over the types of several assemblies checked together, as in unit tests: e.g. every
        /// assembly of the app, or a plugin's library and its parts.
        /// </summary>
        /// <param name="assemblies">the assemblies (duplicates are checked once)</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        /// <exception cref="ArgumentException">no assembly is given</exception>
        /// <exception cref="InvalidOperationException">some types of an assembly cannot be loaded; or two of the
        /// assemblies have types of the same wire name, or implement the same remote service</exception>
        public static new ApplicationConventionContext For(IEnumerable<Assembly> assemblies,
            ConventionOptions options = null)
        {
            var list = GetAssemblies(assemblies);
            return new ApplicationConventionContext(AssemblyScan.Of(list), list, null, options, ConventionScope.UnitTest);
        }

        /// <summary>
        /// Creates a context over a few types, as in unit tests, e.g. for testing a rule.
        /// </summary>
        /// <param name="types">the types</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        public static new ApplicationConventionContext For(IEnumerable<Type> types, ConventionOptions options = null)
        {
            if (null == types) throw new ArgumentNullException(nameof(types));
            return new ApplicationConventionContext(AssemblyScan.Of(types.Where(t => null != t).Distinct().ToList()),
                Array.Empty<Assembly>(), null, options, ConventionScope.UnitTest);
        }

        /// <summary>
        /// Creates the context of one remote use case (<see cref="CarmaConventions.Validate(Type, ConventionOptions)"/>).
        /// </summary>
        internal static ApplicationConventionContext ForUseCase(Type useCaseType, Type interfaceType,
            ConventionOptions options)
            => new ApplicationConventionContext(AssemblyScan.Of(new[] { interfaceType ?? useCaseType }),
                Array.Empty<Assembly>(), null, options, ConventionScope.UnitTest,
                null == interfaceType ? Type.EmptyTypes : new[] { interfaceType });

        /// <summary>
        /// Creates the context of an exception factory (<see cref="CarmaConventions.ValidateExceptionFactory"/>).
        /// </summary>
        internal static ApplicationConventionContext ForExceptionFactory(IExceptionFactory factory,
            ConventionOptions options)
            => new ApplicationConventionContext(AssemblyScan.Of(new[] { factory.GetType() }), Array.Empty<Assembly>(),
                null, options, ConventionScope.UnitTest, exceptionFactory: factory);

        /// <summary>
        /// Creates the context of the app's container (<see cref="CarmaConventions.ValidateContainer"/>): no types, the
        /// services.
        /// </summary>
        internal static ApplicationConventionContext ForContainer(IServiceProvider services, ConventionOptions options)
            => new ApplicationConventionContext(AssemblyScan.Of(Type.EmptyTypes), Array.Empty<Assembly>(), null, options,
                ConventionScope.UnitTest, serviceProvider: services);

        /// <summary>
        /// Creates the context of a plugin at startup: its library and parts.
        /// </summary>
        internal static ApplicationConventionContext ForPlugin(PluginAssembly plugin, AssemblyScan scan,
            ConventionOptions options)
            => new ApplicationConventionContext(scan, plugin.Assemblies.ToList(), plugin, options,
                ConventionScope.Startup);
    }
}
