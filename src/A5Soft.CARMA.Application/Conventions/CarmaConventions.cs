using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Application.Conventions.Rules;
using A5Soft.CARMA.Application.IoC;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions
{
    /// <summary>
    /// Checks the conventions of a CARMA app that compile but fail later, by rules (<see cref="IConventionRule"/>):
    /// the framework's built-in ones (<see cref="Rules"/>, named in <see cref="CarmaRules"/>) and the app's own
    /// (<see cref="ConventionOptions.Rules"/>). Meant for unit tests over every assembly of the app;
    /// <see cref="IoCManagerBase"/> runs the startup rules (<see cref="ConventionScope.Startup"/>) over every plugin.
    /// </summary>
    /// <remarks>
    /// <para>Run it in unit tests:</para>
    /// <list type="bullet">
    /// <item><see cref="Validate(IEnumerable{Assembly}, ConventionOptions)"/> over every assembly of the app together
    /// (domain, application, resources), so that a breach fails the build (<see cref="ConventionReport.ThrowIfErrors"/>),
    /// one test per rule if wished (<see cref="GetRules(IEnumerable{Assembly}, ConventionOptions)"/>,
    /// <see cref="ConventionReport.For"/>). Checked together, the resources' orphan texts are found over every assembly's keys
    /// (<see cref="CarmaRules.ResourceUsage"/>); a plugin's unit tests check its library and parts together the same way;</item>
    /// <item><see cref="ValidateContainer"/> over the app's container, as the IoC manager composed it: services,
    /// menus, the exception factory (or <see cref="ValidateExceptionFactory"/> over a factory alone).</item>
    /// </list>
    /// <para>An app's or plugin's own rules (<see cref="ConventionRuleAttribute"/>) are found in the assemblies checked
    /// and run with the built-in ones; the app's startup rules also run over every plugin at startup, and over a plugin
    /// checked as its host's (<see cref="ConventionOptions.AsPlugin"/>) in the plugin's unit tests.</para>
    /// <para>The built-in rules, by scope (the rule classes tell the details):</para>
    /// <list type="bullet">
    /// <item><b>Unit tests and startup</b> (reflection only): <see cref="CarmaRules.Authorization"/>,
    /// <see cref="CarmaRules.LocalUseCase"/>, <see cref="CarmaRules.SingletonDependencies"/>,
    /// <see cref="CarmaRules.NoStaticDomainState"/> (the security rules), <see cref="CarmaRules.LocalMethodShape"/>,
    /// <see cref="CarmaRules.UseCaseSignature"/>, <see cref="CarmaRules.IdentityType"/>,
    /// <see cref="CarmaRules.EntityToString"/>, <see cref="CarmaRules.RepositoryShape"/> (the walk of its values in
    /// unit tests only), <see cref="CarmaRules.ChildFields"/>, <see cref="CarmaRules.DomainObjectShape"/>,
    /// <see cref="CarmaRules.ReadOnlyShape"/> (the getters' IL in unit tests only).</item>
    /// <item><b>Unit tests only</b>: <see cref="CarmaRules.LocalMethodInvoker"/> (compiles),
    /// <see cref="CarmaRules.WireSerializability"/> and <see cref="CarmaRules.LookupShape"/> (Json contracts, the most
    /// costly), <see cref="CarmaRules.DomainMetadata"/> (also run when metadata is built),
    /// <see cref="CarmaRules.MetadataTextFormat"/> and <see cref="CarmaRules.ResourceKeys"/> (texts, in every culture),
    /// <see cref="CarmaRules.ResourceUsage"/> and <see cref="CarmaRules.SessionLogging"/> (warnings),
    /// <see cref="CarmaRules.Actions"/>, <see cref="CarmaRules.Forms"/> and <see cref="CarmaRules.UserMenu"/> (checked
    /// at startup by their catalogs anyway), <see cref="CarmaRules.PluginAcceptance"/> (a plugin given its host),
    /// <see cref="CarmaRules.TrackedSetters"/> (reads IL), <see cref="CarmaRules.DtoShape"/> (Json contracts),
    /// <see cref="CarmaRules.DtoRoundTrip"/> and <see cref="CarmaRules.ReadOnlyRoundTrip"/> (on samples: create
    /// instances), <see cref="CarmaRules.ClientCaching"/> (looks for the use cases), <see cref="CarmaRules.LookupDeclared"/>
    /// (reads IL).</item>
    /// <item><b>Over a container</b>: <see cref="CarmaRules.ServiceResolution"/>, <see cref="CarmaRules.MainMenuBuild"/>,
    /// <see cref="CarmaRules.UserMenuBuild"/>, <see cref="CarmaRules.ExceptionFactory"/> (or over a factory).</item>
    /// </list>
    /// <para>A rule that does not apply to a type or member is suppressed there, with a justification
    /// (<see cref="SuppressConventionAttribute"/>, or <see cref="ConventionOptions.Suppress"/> for a type that cannot
    /// carry it); a rule an app does not follow at all is disabled (<see cref="ConventionOptions.Disabled"/>). The
    /// security rules cannot be disabled, and only the app's own code can suppress them.</para>
    /// <para>The checks apply to whatever the assemblies contain, so the same call serves a domain assembly, an
    /// application assembly and an assembly holding both. Each run uses contract resolvers of its own, discarded
    /// afterwards, so validation keeps nothing in memory.</para>
    /// </remarks>
    public static class CarmaConventions
    {
        private static readonly HashSet<string> UseCaseRules = new HashSet<string>(
            new[] { CarmaRules.Authorization, CarmaRules.UseCaseSignature, CarmaRules.WireSerializability },
            StringComparer.OrdinalIgnoreCase);

        // the rules over instances (a container, a factory): not run by reflection
        private static readonly HashSet<string> InstanceRules = new HashSet<string>(
            new[] { CarmaRules.ServiceResolution, CarmaRules.MainMenuBuild, CarmaRules.UserMenuBuild,
                CarmaRules.ExceptionFactory }, StringComparer.OrdinalIgnoreCase);


        /// <summary>
        /// Gets the framework's built-in rules: the domain layer's (<see cref="DomainConventions.Rules"/>) and the
        /// application layer's.
        /// </summary>
        public static IReadOnlyList<IConventionRule> Rules { get; } = DomainConventions.Rules
            .Concat(new IConventionRule[]
            {
                new AuthorizationRule(), new LocalUseCaseRule(), new SingletonDependenciesRule(),
                new LocalMethodShapeRule(), new LocalMethodInvokerRule(), new UseCaseSignatureRule(),
                new WireSerializabilityRule(), new LookupShapeRule(), new RepositoryShapeRule(), new DtoShapeRule(),
                new DtoRoundTripRule(), new ReadOnlyRoundTripRule(), new IdentityTypeRule(), new EntityToStringRule(),
                new ClientCachingRule(), new LookupDeclaredRule(), new SessionLoggingRule(), new MetadataTextFormatRule(),
                new ResourceKeysRule(), new ResourceUsageRule(), new ActionsRule(), new FormsRule(), new UserMenuRule(),
                new PluginAcceptanceRule(), new ServiceResolutionRule(), new MainMenuBuildRule(), new UserMenuBuildRule(),
                new ExceptionFactoryRule(), new SystemClockRule()
            })
            .ToList();


        /// <summary>
        /// Gets the rules a run in unit tests applies: the built-in ones and the options' own, not disabled; e.g. for one
        /// test per rule.
        /// </summary>
        /// <param name="options">the options of the run; null for the defaults</param>
        /// <exception cref="InvalidOperationException">two rules have the same name, or a security rule is
        /// disabled</exception>
        public static IReadOnlyList<IConventionRule> GetRules(ConventionOptions options = null)
            => (options ?? new ConventionOptions()).Select(Rules, ConventionScope.UnitTest);

        /// <summary>
        /// Gets the rules a run in unit tests over assemblies applies (<see cref="Validate(IEnumerable{Assembly},
        /// ConventionOptions)"/>): the built-in ones, the options' own and those the assemblies declare
        /// (<see cref="ConventionRuleAttribute"/>), not disabled; for a plugin checked as its host's
        /// (<see cref="ConventionOptions.AsPlugin"/>), also the host's startup rules. E.g. for one test per rule.
        /// </summary>
        /// <param name="assemblies">the assemblies of the run</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        /// <exception cref="InvalidOperationException">two rules have the same name, a security rule is disabled, or a
        /// rule declared is not valid</exception>
        public static IReadOnlyList<IConventionRule> GetRules(IEnumerable<Assembly> assemblies,
            ConventionOptions options = null)
        => GetRules(assemblies, options ?? new ConventionOptions(), out _);

        /// <summary>
        /// Checks an assembly against the rules of unit tests (<see cref="GetRules(IEnumerable{Assembly},
        /// ConventionOptions)"/>). Prefer checking every assembly of the app together
        /// (<see cref="Validate(IEnumerable{Assembly}, ConventionOptions)"/>).
        /// </summary>
        /// <param name="assembly">the assembly</param>
        /// <param name="options">the options of the run (metadata provider, cultures, the app's rules, rules disabled,
        /// suppressions, least severity); null for the defaults</param>
        /// <returns>the violations found</returns>
        /// <exception cref="InvalidOperationException">two rules have the same name, or a security rule is disabled;
        /// or some types of the assembly cannot be loaded</exception>
        public static ConventionReport Validate(Assembly assembly, ConventionOptions options = null)
        {
            if (null == assembly) throw new ArgumentNullException(nameof(assembly));
            return Validate(new[] { assembly }, options);
        }

        /// <summary>
        /// Checks assemblies together against the rules of unit tests (<see cref="GetRules(IEnumerable{Assembly},
        /// ConventionOptions)"/>; the rules they declare included): every assembly of the app (domain, application,
        /// resources), or a plugin's library and its parts, given its host (<see cref="ConventionOptions.AsPlugin"/>).
        /// They are scanned as one, and a rule over an assembly's own declarations (resources, actions, forms, user menu)
        /// checks each in turn. The rules over a container are run by <see cref="ValidateContainer"/>.
        /// </summary>
        /// <param name="assemblies">the assemblies (duplicates are checked once)</param>
        /// <param name="options">the options of the run (metadata provider, cultures, the app's rules, rules disabled,
        /// suppressions, least severity); null for the defaults</param>
        /// <returns>the violations found</returns>
        /// <exception cref="ArgumentException">no assembly is given</exception>
        /// <exception cref="InvalidOperationException">two rules have the same name, a security rule is disabled, or a
        /// rule declared is not valid; some types of an assembly cannot be loaded; or two of the assemblies have types
        /// of the same wire name, or implement the same remote service</exception>
        public static ConventionReport Validate(IEnumerable<Assembly> assemblies, ConventionOptions options = null)
        {
            options = options ?? new ConventionOptions();

            var context = ApplicationConventionContext.For(assemblies, options);

            // the rules over instances do not run by reflection, nor the plugin's acceptance without a host (so that
            // their suppressions are not taken as unused)
            var rules = GetRules(context.Assemblies, options, out var declared)
                .Where(r => !InstanceRules.Contains(r.Name)
                    && (r.Name != CarmaRules.PluginAcceptance || options.Host.Count > 0));
            return DomainConventions.Run(context.Description, context, rules, declared);
        }

        /// <summary>
        /// Checks an assembly (<see cref="Validate(Assembly, ConventionOptions)"/>), and throws if there is an error.
        /// </summary>
        /// <exception cref="InvalidOperationException">there are errors; the message lists them</exception>
        public static void EnsureValid(Assembly assembly, ConventionOptions options = null)
            => Validate(assembly, options).ThrowIfErrors();

        /// <summary>
        /// Checks assemblies together (<see cref="Validate(IEnumerable{Assembly}, ConventionOptions)"/>), and throws if
        /// there is an error.
        /// </summary>
        /// <exception cref="InvalidOperationException">there are errors; the message lists them</exception>
        public static void EnsureValid(IEnumerable<Assembly> assemblies, ConventionOptions options = null)
            => Validate(assemblies, options).ThrowIfErrors();

        /// <summary>
        /// Checks one remote use case against the rules over a use case: <see cref="CarmaRules.Authorization"/>,
        /// <see cref="CarmaRules.UseCaseSignature"/> (which also reports a type that is no remote use case) and
        /// <see cref="CarmaRules.WireSerializability"/>, unless disabled.
        /// </summary>
        /// <param name="useCaseType">a use case interface (marked with [UseCase] or [RemoteService]) or a class
        /// implementing exactly one</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        /// <returns>the violations found</returns>
        /// <exception cref="InvalidOperationException">a security rule is disabled</exception>
        public static ConventionReport Validate(Type useCaseType, ConventionOptions options = null)
        {
            if (null == useCaseType) throw new ArgumentNullException(nameof(useCaseType));
            options = options ?? new ConventionOptions();

            var rules = options.Select(Rules, ConventionScope.UnitTest).Where(r => UseCaseRules.Contains(r.Name)).ToList();
            var interfaceType = FindRemoteInterface(useCaseType, out var error);
            var context = ApplicationConventionContext.ForUseCase(useCaseType, interfaceType, options);

            var signature = rules.FirstOrDefault(r => r.Name == CarmaRules.UseCaseSignature);
            if (null == interfaceType && null != signature) context.Report(signature, useCaseType, string.Empty, error);

            return DomainConventions.Run($"Use case {useCaseType}", context, rules);
        }

        /// <summary>
        /// Checks one use case (<see cref="Validate(Type, ConventionOptions)"/>), and throws if there is an error.
        /// </summary>
        /// <exception cref="InvalidOperationException">there are errors; the message lists them</exception>
        public static void EnsureValid(Type useCaseType, ConventionOptions options = null)
            => Validate(useCaseType, options).ThrowIfErrors();

        /// <summary>
        /// Checks the app's exception factory (<see cref="CarmaRules.ExceptionFactory"/>), unless disabled.
        /// </summary>
        /// <param name="factory">the app's implementation</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        /// <returns>the violations found</returns>
        /// <exception cref="InvalidOperationException">a security rule is disabled</exception>
        public static ConventionReport ValidateExceptionFactory(IExceptionFactory factory, ConventionOptions options = null)
        {
            if (null == factory) throw new ArgumentNullException(nameof(factory));
            options = options ?? new ConventionOptions();

            var rules = options.Select(Rules, ConventionScope.UnitTest)
                .Where(r => r.Name == CarmaRules.ExceptionFactory).ToList();
            return DomainConventions.Run($"Exception factory {factory.GetType().Name}",
                ApplicationConventionContext.ForExceptionFactory(factory, options), rules);
        }

        /// <summary>
        /// Checks the app's exception factory (<see cref="ValidateExceptionFactory"/>), and throws if there is an error.
        /// </summary>
        /// <exception cref="InvalidOperationException">there are errors; the message lists them</exception>
        public static void EnsureValid(IExceptionFactory factory, ConventionOptions options = null)
            => ValidateExceptionFactory(factory, options).ThrowIfErrors();


        /// <summary>
        /// Checks the app's container, as the IoC manager composed it, against the rules over a container: every
        /// service resolves (<see cref="CarmaRules.ServiceResolution"/>), the main menu and the user menu build in
        /// every culture checked (<see cref="CarmaRules.MainMenuBuild"/>, <see cref="CarmaRules.UserMenuBuild"/>), and
        /// the exception factory (<see cref="CarmaRules.ExceptionFactory"/>); and the options' own rules
        /// (<see cref="ApplicationConventionContext.ServiceProvider"/>). Each scope is a made-up administrator's, in a
        /// test tenant for a tenant based app. Resolving every service runs the constructors of every singleton: use a
        /// container configured for tests.
        /// </summary>
        /// <param name="services">the app's container</param>
        /// <param name="options">the options of the run (cultures, the app's rules, rules disabled, suppressions,
        /// least severity); null for the defaults</param>
        /// <returns>the violations found</returns>
        /// <exception cref="InvalidOperationException">two rules have the same name, or a security rule is
        /// disabled</exception>
        public static ConventionReport ValidateContainer(IServiceProvider services, ConventionOptions options = null)
        {
            if (null == services) throw new ArgumentNullException(nameof(services));
            options = options ?? new ConventionOptions();

            var rules = options.Select(Rules, ConventionScope.UnitTest)
                .Where(r => InstanceRules.Contains(r.Name) || options.Rules.Contains(r)).ToList();
            return DomainConventions.Run("Container", ApplicationConventionContext.ForContainer(services, options), rules);
        }

        /// <summary>
        /// Checks the app's container (<see cref="ValidateContainer"/>), and throws if there is an error.
        /// </summary>
        /// <exception cref="InvalidOperationException">there are errors; the message lists them</exception>
        public static void EnsureValid(IServiceProvider services, ConventionOptions options = null)
            => ValidateContainer(services, options).ThrowIfErrors();


        /// <summary>
        /// Checks a plugin at startup against the startup rules (<see cref="ConventionScope.Startup"/>): reflection
        /// only, cheap; safe to run for several plugins in parallel. The plugin's suppressions of the security rules are
        /// ignored, and so are the options' (the app's) of the security rules for the plugin's types.
        /// </summary>
        /// <param name="plugin">the plugin</param>
        /// <param name="scan">its scan (library and parts)</param>
        /// <param name="options">the options of the run (the app's startup options)</param>
        /// <param name="rules">the startup rules: the framework's and the app's own
        /// (<see cref="ConventionOptions.Select(IEnumerable{IConventionRule}, ConventionScope, IEnumerable{IConventionRule})"/>)</param>
        internal static ConventionReport ValidateAtStartup(PluginAssembly plugin, AssemblyScan scan,
            ConventionOptions options, IReadOnlyList<IConventionRule> rules)
            => DomainConventions.Run($"Plugin {plugin}", ApplicationConventionContext.ForPlugin(plugin, scan, options),
                rules);

        /// <summary>
        /// Gets the rules of a run in unit tests over assemblies (see the public overload), and every rule declared to the
        /// run: the assemblies' own and the host's, whatever their scope.
        /// </summary>
        private static IReadOnlyList<IConventionRule> GetRules(IEnumerable<Assembly> assemblies, ConventionOptions options,
            out IReadOnlyList<IConventionRule> declared)
        {
            if (null == assemblies) throw new ArgumentNullException(nameof(assemblies));

            var own = DomainConventions.FindRules(assemblies);
            var host = options.Host.Count < 1 ? (IReadOnlyList<IConventionRule>)Array.Empty<IConventionRule>()
                : DomainConventions.FindRules(options.Host);
            var hostRules = host.Where(r => (r.Scope & ConventionScope.Startup) != 0).ToList();
            var rules = options.Select(Rules, ConventionScope.UnitTest, own.Concat(hostRules)).ToList();

            // the host's startup-only rules run too, as at startup
            rules.AddRange(hostRules.Where(r => !options.Disabled.Contains(r.Name)
                && rules.All(o => o.GetType() != r.GetType())));

            declared = own.Concat(host).ToList();
            return rules;
        }

        private static Type FindRemoteInterface(Type useCaseType, out string error)
        {
            error = null;
            if (useCaseType.IsInterface)
            {
                if (useCaseType.IsDefined(typeof(RemoteServiceAttribute), false)) return useCaseType;
                error = "is not marked with [UseCase] or [RemoteService]";
                return null;
            }

            var candidates = useCaseType.GetInterfaces()
                .Where(i => i.IsDefined(typeof(RemoteServiceAttribute), false))
                .ToList();
            candidates = candidates.Where(c => !candidates.Any(o => o != c && c.IsAssignableFrom(o))).ToList();

            if (candidates.Count == 1) return candidates[0];

            error = candidates.Count == 0
                ? "does not implement a use case interface"
                : "implements more than one use case interface";
            return null;
        }
    }
}
