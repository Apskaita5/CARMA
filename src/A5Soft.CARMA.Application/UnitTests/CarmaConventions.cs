using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using A5Soft.CARMA.Application.Authorization;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.DataPortal;
using A5Soft.CARMA.Application.DataPortal.Protocol;
using A5Soft.CARMA.Application.IoC;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation;
using A5Soft.CARMA.Application.Navigation.Actions;
using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Application.Navigation.Forms;
using A5Soft.CARMA.Application.Navigation.UserMenus.Model;
using A5Soft.CARMA.Application.Retry;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.IoC;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.UnitTests;
using Newtonsoft.Json.Serialization;

namespace A5Soft.CARMA.Application.UnitTests
{
    /// <summary>
    /// Checks the conventions of a CARMA app that compile but fail later: the data portal (as it will actually
    /// serialize), authorization, identities, services, the descriptions of entities, the metadata texts, the actions
    /// and the forms. Meant for unit tests, over every assembly of the app; <see cref="IoCManagerBase"/> runs the
    /// structural part over every plugin at startup.
    /// </summary>
    /// <remarks>
    /// <para>Run it:</para>
    /// <list type="bullet">
    /// <item><see cref="Validate(Assembly, IMetadataProvider, IEnumerable{CultureInfo})"/> in a unit test, over every
    /// assembly declaring or implementing use cases, entities, actions or forms, so that a breach fails the build. With
    /// 10–20k use cases expect tens of seconds.</item>
    /// <item><see cref="ValidateExceptionFactory"/> in a unit test, over the app's <see cref="IExceptionFactory"/>.</item>
    /// <item><see cref="Validate(Type)"/> for one use case, e.g. a plugin's at startup.</item>
    /// </list>
    /// <para><b>Data portal</b>, at any depth of a remote method's parameters and result:</para>
    /// <list type="bullet">
    /// <item>a use case has exactly one [RemoteMethod], returning <c>Task</c> or <c>Task&lt;T&gt;</c>; a local use
    /// case none;</item>
    /// <item>a local use case has at most one [LocalMethod] (the method actions invoke), returning <c>Task</c> or
    /// <c>Task&lt;T&gt;</c>, with at most a last cancellation token besides its arguments; a remote use case none
    /// (checked for every use case interface the assembly declares, implemented there or not);</item>
    /// <item>a domain object (<see cref="IDtoSerializable{TDto}"/>) is allowed only as a top-level parameter
    /// or result, where it travels as its DTO; nested in a value (a POCO, a DTO, a list) it is refused;</item>
    /// <item>no abstract class or interface, except the collection interfaces Json.NET creates a list or a
    /// dictionary for (<c>IEnumerable&lt;T&gt;</c>, <c>IList&lt;T&gt;</c>, <c>IReadOnlyDictionary&lt;K,V&gt;</c>, …);</item>
    /// <item>no untyped member: <see cref="object"/>, <c>JToken</c>, non-generic collections;</item>
    /// <item>no <see cref="Stream"/>: a file is a <see cref="FileContent"/>;</item>
    /// <item>a lookup or a query result has a [SerializationConstructor]; any other class has one or a public
    /// parameterless constructor (or a single public constructor, which Json.NET uses);</item>
    /// <item>a serialization constructor is private, and each of its parameters matches a serialized
    /// property of the same name and type;</item>
    /// <item>a dictionary key is a string, an enum or a primitive-like value (enforced at run time as well, by the
    /// contract resolver).</item>
    /// </list>
    /// <para>A <see cref="Type"/> value is allowed: it is resolved through the trusted wire types at run time. For a
    /// generic remote method, the parameters that depend on its generic arguments are checked through the
    /// lookup types instead, which are validated with the assembly.</para>
    /// <para><b>Authorization</b>, of every use case interface:</para>
    /// <list type="bullet">
    /// <item>it carries <see cref="AuthorizeAttribute"/>, <see cref="AllowAnonymousAttribute"/> or
    /// <see cref="AllowSecondFactorPendingAttribute"/> (a lookup service's interface: <see cref="AllowAnonymousAttribute"/>,
    /// as the service authorizes against the requesting use case);</item>
    /// <item>each permission type is a concrete <see cref="Permission"/> with a public parameterless constructor;</item>
    /// <item>an app scoped use case does not require only tenant scoped permissions, which no one could hold
    /// outside a tenant.</item>
    /// </list>
    /// <para><b>Identities</b>: an identity type (deriving from <see cref="CarmaIdentity"/>) has a private
    /// [SerializationConstructor] and no writable field.</para>
    /// <para><b>Services</b> (unit tests only): a singleton service takes only singletons; the app's
    /// <see cref="IExceptionFactory"/> returns exceptions with a message, and <see cref="IExceptionFactory.ServiceUnavailable"/>
    /// keeps the thrown exception as its inner exception (<see cref="ValidateExceptionFactory"/>).</para>
    /// <para><b>Descriptions and rows</b> (also for plugins at startup):</para>
    /// <list type="bullet">
    /// <item>every concrete class deriving from <see cref="EntityQueryResultBase{T}"/>,
    /// <see cref="EntityQueryResultItemBase{T}"/>, <see cref="DomainEntity{T}"/> or <see cref="LookupBase{T}"/> overrides
    /// <c>ToString()</c> (itself or through a base) with a short localized description of the entity: the actions
    /// fill <c>{0}</c> of their texts with it, and the GUI shows it (e.g. a combo box shows a lookup). That it is short
    /// and localized is a convention;</item>
    /// <item>a query result item (<see cref="QueryResultItemBase"/>) exposes no public setter: rows are replaced, never
    /// changed in place.</item>
    /// </list>
    /// <para><b>Metadata texts</b> (unit tests only), of every use case interface, in every culture given: the
    /// confirmation question, the bulk confirmation question and the success message are well-formed format strings
    /// filling at most <c>{0}</c> (literal braces doubled). What <c>{0}</c> means is a convention
    /// (<see cref="Domain.Metadata.DataAnnotations.UseCaseDescriptionAttribute"/>).</para>
    /// <para><b>Actions</b> (unit tests only; at startup for every app): every check of
    /// <see cref="Navigation.Actions.ActionCatalog"/> over the assembly's declarations (with the row descriptions of the
    /// assemblies it references), and <c>Confirm()</c> against the metadata.</para>
    /// <para><b>Forms</b> (unit tests only; at startup for every app): no two forms of the assembly serve a use case as
    /// the same kind, and a form serves only use case interfaces (<see cref="Navigation.Forms.FormRegistry"/>).</para>
    /// <para>Each run uses its own contract resolver, discarded afterwards, so validation keeps nothing in
    /// memory.</para>
    /// <para><b>User menu</b> (unit tests only; at startup for every app): the assembly defines at most one, and it
    /// passes every check of <see cref="UserMenuCatalog"/> (use cases, arguments, the tenants query, no tenant scoped
    /// items), and <c>Confirm()</c> against the metadata.</para>
    /// </remarks>
    public static class CarmaConventions
    {
        /// <summary>
        /// Checks one use case. Meant for plugin use cases at startup.
        /// </summary>
        /// <param name="useCaseType">a use case interface (marked with [UseCase] or [RemoteService]) or a class
        /// implementing exactly one</param>
        /// <returns>every violation found; empty if none</returns>
        public static IReadOnlyList<ConventionViolation> Validate(Type useCaseType)
        {
            if (null == useCaseType) throw new ArgumentNullException(nameof(useCaseType));

            var violations = new List<ConventionViolation>();
            var interfaceType = FindRemoteInterface(useCaseType, violations);
            if (null != interfaceType)
            {
                ValidateAuthorization(interfaceType, violations);
                new Walker(violations).ValidateUseCase(interfaceType);
            }

            return violations;
        }

        /// <summary>
        /// Checks an assembly (<see cref="Validate(Assembly, IMetadataProvider, IEnumerable{CultureInfo})"/>), and throws
        /// if it breaches the conventions.
        /// </summary>
        /// <param name="assembly">the assembly</param>
        /// <param name="metadata">the app's metadata provider; null for the framework's default</param>
        /// <param name="cultures">the cultures whose metadata texts are checked; null for the current UI culture</param>
        /// <exception cref="InvalidOperationException">the conventions are breached; the message lists the
        /// violations</exception>
        public static void EnsureValid(Assembly assembly, IMetadataProvider metadata = null,
            IEnumerable<CultureInfo> cultures = null)
        {
            var violations = Validate(assembly, metadata, cultures);
            if (violations.Count > 0) throw new InvalidOperationException(
                ConventionViolation.Format($"Assembly {assembly.GetName().Name}", violations));
        }

        /// <summary>
        /// Checks the app's exception factory (<see cref="ValidateExceptionFactory"/>), and throws if it breaches the
        /// conventions.
        /// </summary>
        /// <exception cref="InvalidOperationException">the conventions are breached; the message lists the
        /// violations</exception>
        public static void EnsureValid(IExceptionFactory factory)
        {
            var violations = ValidateExceptionFactory(factory);
            if (violations.Count > 0) throw new InvalidOperationException(
                ConventionViolation.Format($"Exception factory {factory.GetType().Name}", violations));
        }

        /// <summary>
        /// Checks one use case, and throws if it breaches the conventions.
        /// </summary>
        /// <exception cref="InvalidOperationException">the conventions are breached; the message lists the
        /// violations (<see cref="Validate(Type)"/> returns them as a list)</exception>
        public static void EnsureValid(Type useCaseType)
        {
            var violations = Validate(useCaseType);
            if (violations.Count > 0) throw new InvalidOperationException(
                ConventionViolation.Format($"Use case {useCaseType}", violations));
        }


        /// <summary>
        /// Checks an assembly against every convention (see the remarks of <see cref="CarmaConventions"/>), with the
        /// framework's default metadata provider in the current UI culture. Meant for unit tests.
        /// </summary>
        public static IReadOnlyList<ConventionViolation> Validate(Assembly assembly) => Validate(assembly, null, null);

        /// <summary>
        /// Checks an assembly against every convention (see the remarks of <see cref="CarmaConventions"/>). Meant for
        /// unit tests.
        /// </summary>
        /// <param name="assembly">the assembly</param>
        /// <param name="metadata">the app's metadata provider, for the metadata texts and the actions' confirmations;
        /// null for the framework's default (<see cref="DefaultMetadataProvider"/>)</param>
        /// <param name="cultures">the cultures whose metadata texts are checked, each under that culture; null for the
        /// current UI culture</param>
        /// <returns>every violation found; empty if none</returns>
        public static IReadOnlyList<ConventionViolation> Validate(Assembly assembly, IMetadataProvider metadata,
            IEnumerable<CultureInfo> cultures)
        {
            if (null == assembly) throw new ArgumentNullException(nameof(assembly));
            metadata = metadata ?? new DefaultMetadataProvider();

            var scan = AssemblyScan.Of(assembly);
            var violations = Validate(scan);
            // unit tests only: not part of plugin validation at startup
            ValidateSingletonDependencies(scan, violations);
            ValidateMetadataTexts(scan, metadata, (cultures ?? new[] { CultureInfo.CurrentUICulture }).ToList(), violations);
            ValidateActions(assembly, scan, metadata, violations);
            ValidateForms(assembly, scan, violations);
            ValidateUserMenu(scan, metadata, violations);
            return violations;
        }

        /// <summary>
        /// Checks the app's exception factory with probe exceptions: every member returns an exception with a non-empty
        /// message, and <see cref="IExceptionFactory.ServiceUnavailable"/> keeps the thrown exception as its inner
        /// exception (without it, retries and the transient stop of repeated actions break). Meant for unit tests.
        /// </summary>
        /// <param name="factory">the app's implementation</param>
        /// <returns>every violation found; empty if none</returns>
        public static IReadOnlyList<ConventionViolation> ValidateExceptionFactory(IExceptionFactory factory)
        {
            if (null == factory) throw new ArgumentNullException(nameof(factory));

            var violations = new List<ConventionViolation>();
            var type = factory.GetType();

            Exception Probe(string member, Func<Exception> create)
            {
                Exception result;
                try
                {
                    result = create();
                }
                catch (Exception ex)
                {
                    violations.Add(new ConventionViolation(type, member, $"throws {ex.GetType().Name}: {ex.Message}"));
                    return null;
                }

                if (null == result) violations.Add(new ConventionViolation(type, member, "returns no exception"));
                else if (string.IsNullOrWhiteSpace(result.Message))
                    violations.Add(new ConventionViolation(type, member, "returns an exception without a message"));
                return result;
            }

            Probe(nameof(IExceptionFactory.NotAuthorized),
                () => factory.NotAuthorized(Array.Empty<Permission>(), "probe"));
            Probe(nameof(IExceptionFactory.AdminOnly), () => factory.AdminOnly("probe"));
            Probe(nameof(IExceptionFactory.VersionMismatch), () => factory.VersionMismatch(new VersionMismatchData
            {
                ClientAppName = "probe", ClientAppVersion = new Version(1, 0), ServerAppName = "probe",
                ServerAppVersion = new Version(2, 0), Reason = "probe"
            }, new InvalidOperationException("probe")));
            Probe(nameof(IExceptionFactory.InternalError),
                () => factory.InternalError(new InvalidOperationException("probe"), "probe-correlation-id"));

            var transient = new TransientException("probe service", TimeSpan.FromMinutes(5), "probe");
            var thrown = new InvalidOperationException("probe", transient);
            var unavailable = Probe(nameof(IExceptionFactory.ServiceUnavailable),
                () => factory.ServiceUnavailable(transient, thrown));
            if (null != unavailable && unavailable.ToTransientException() != transient)
                violations.Add(new ConventionViolation(type, nameof(IExceptionFactory.ServiceUnavailable),
                    "drops the thrown exception: pass it as the inner exception, so that the transient one is still found"));

            return violations;
        }


        /// <summary>
        /// Checks every use case and lookup type of a scan. Names are unique within a scan; across scans the
        /// merge checks them.
        /// </summary>
        internal static List<ConventionViolation> Validate(AssemblyScan scan)
        {
            var violations = new List<ConventionViolation>();
            var walker = new Walker(violations);

            // a local use case: authorized like a remote one, never called through the data portal
            foreach (var localUseCase in scan.ServiceImplementations
                .Select(s => s.InterfaceType)
                .Where(i => null != i && i.IsDefined(typeof(LocalUseCaseAttribute), false))
                .Distinct())
            {
                ValidateAuthorization(localUseCase, violations);
                if (localUseCase.GetMethods().Any(m => m.IsDefined(typeof(RemoteMethodAttribute), false)))
                    violations.Add(new ConventionViolation(localUseCase, string.Empty,
                        "is a local use case, so it takes no [RemoteMethod]"));
            }

            // [LocalMethod]: the method of a local use case that actions invoke; never on a remote one
            foreach (var useCase in scan.UseCaseInterfaces)
            {
                var localMethods = new[] { useCase }.Concat(useCase.GetInterfaces()).SelectMany(i => i.GetMethods())
                    .Where(m => m.IsDefined(typeof(LocalMethodAttribute), false)).Distinct().ToList();
                if (localMethods.Count < 1) continue;

                if (!useCase.IsDefined(typeof(LocalUseCaseAttribute), false))
                    violations.Add(new ConventionViolation(useCase, localMethods[0].Name,
                        "is marked [LocalMethod], but the use case is not a local one: a remote use case invokes its [RemoteMethod]"));
                else if (localMethods.Count > 1)
                    violations.Add(new ConventionViolation(useCase, string.Empty,
                        $"has {localMethods.Count} methods marked [LocalMethod]: at most one is allowed"));
                else if (!UseCaseMethod.TryGet(useCase, out _, out var error))
                    violations.Add(new ConventionViolation(useCase, localMethods[0].Name, error));
            }

            foreach (var useCase in scan.RemoteServices.Values)
            {
                ValidateAuthorization(useCase, violations);
                walker.ValidateUseCase(useCase);
            }
            foreach (var identityType in scan.IdentityTypes)
                violations.AddRange(CarmaIdentity.GetDefects(identityType)
                    .Select(d => new ConventionViolation(identityType, string.Empty, d)));

            // the descriptions of entities, and rows replaced, never changed
            foreach (var type in scan.DescribedTypes.Where(t => !EntityReferences.HasOwnToString(t)))
                violations.Add(new ConventionViolation(type, string.Empty, "does not override ToString(): it returns a " +
                    "short localized description of the entity, which the actions and the GUI show"));
            foreach (var type in scan.QueryResultItemTypes)
                foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => null != p.GetSetMethod(false)))
                    violations.Add(new ConventionViolation(type, property.Name, "has a public setter: a row is replaced " +
                        "by a new one (e.g. made by a With... method), never changed in place"));

            // the lookups declared in the scanned assembly are among its trusted wire types (with their entity
            // types, which are skipped here, as they are not lookups)
            foreach (var type in scan.TrustedWireTypes.Values)
                if (null != AssemblyScan.GetLookupEntityType(type)) walker.ValidateLookup(type);

            return violations;
        }

        /// <summary>
        /// The metadata texts of every use case interface of the scan, in every culture: well-formed format strings filling
        /// at most <c>{0}</c>.
        /// </summary>
        private static void ValidateMetadataTexts(AssemblyScan scan, IMetadataProvider metadata,
            IReadOnlyList<CultureInfo> cultures, List<ConventionViolation> violations)
        {
            if (scan.UseCaseInterfaces.Count < 1) return;

            var uiCulture = CultureInfo.CurrentUICulture;
            var culture = CultureInfo.CurrentCulture;
            try
            {
                foreach (var current in cultures)
                {
                    CultureInfo.CurrentUICulture = current;
                    CultureInfo.CurrentCulture = current;

                    foreach (var useCase in scan.UseCaseInterfaces)
                    {
                        void Check(string member, Func<IUseCaseMetadata, string> get)
                        {
                            string text;
                            try
                            {
                                text = get(metadata.GetUseCaseMetadata(useCase));
                            }
                            catch (Exception ex)
                            {
                                violations.Add(new ConventionViolation(useCase, member,
                                    $"cannot be read in culture '{current.Name}': {ex.Message}"));
                                return;
                            }

                            if (string.IsNullOrEmpty(text)) return;
                            try
                            {
                                string.Format(CultureInfo.InvariantCulture, text, "probe");
                            }
                            catch (FormatException)
                            {
                                violations.Add(new ConventionViolation(useCase, member, $"in culture '{current.Name}' is " +
                                    $"not a well-formed format string (\"{text}\"): only {{0}} is filled in, and literal " +
                                    "braces are doubled"));
                            }
                        }

                        Check(nameof(IUseCaseMetadata.GetConfirmationQuestion), m => m?.GetConfirmationQuestion());
                        Check(nameof(IUseCaseMetadata.GetBulkConfirmationQuestion), m => m?.GetBulkConfirmationQuestion());
                        Check(nameof(IUseCaseMetadata.GetSuccessMessage), m => m?.GetSuccessMessage());
                    }
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = uiCulture;
                CultureInfo.CurrentCulture = culture;
            }
        }

        /// <summary>
        /// The action declarations of the assembly, with the row descriptions of the assemblies it references; a plugin
        /// (marked <see cref="PluginIdAttribute"/>) as a plugin. Only violations of the assembly's own declarations are
        /// reported.
        /// </summary>
        private static void ValidateActions(Assembly assembly, AssemblyScan scan, IMetadataProvider metadata,
            List<ConventionViolation> violations)
        {
            if (scan.ActionDeclarationTypes.Count < 1) return;

            var referenced = new List<Type>();
            foreach (var name in assembly.GetReferencedAssemblies())
            {
                Assembly reference;
                try
                {
                    reference = Assembly.Load(name);
                }
                catch (Exception)
                {
                    continue;   // not loadable here: its descriptions are not needed for this assembly's checks
                }

                if (reference.GetReferencedAssemblies().Any(r => r.Name == typeof(CarmaConventions).Assembly.GetName().Name))
                    referenced.AddRange(AssemblyScan.Of(reference).ActionDeclarationTypes
                        .Where(t => IsRowDescription(t)));
            }

            var isPlugin = assembly.IsDefined(typeof(PluginIdAttribute), false);
            var (catalog, found) = isPlugin
                ? ActionCatalog.Build(referenced, new[] { (new PluginAssembly(assembly, AppContext.BaseDirectory),
                    (IEnumerable<Type>)scan.ActionDeclarationTypes) })
                : ActionCatalog.Build(scan.ActionDeclarationTypes.Concat(referenced), null);

            violations.AddRange(found.Concat(catalog.GetMetadataViolations(metadata))
                .Where(v => v.Subject?.Assembly == assembly));
        }

        /// <summary>
        /// The forms of the assembly: no two serve a use case as the same kind, and they serve only use case interfaces.
        /// </summary>
        private static void ValidateForms(Assembly assembly, AssemblyScan scan, List<ConventionViolation> violations)
        {
            if (scan.FormTypes.Count < 1) return;

            var (_, found) = assembly.IsDefined(typeof(PluginIdAttribute), false)
                ? FormRegistry.Build(Type.EmptyTypes, new[] { (new PluginAssembly(assembly, AppContext.BaseDirectory),
                    (IEnumerable<Type>)scan.FormTypes) })
                : FormRegistry.Build(scan.FormTypes, null);
            violations.AddRange(found);
        }

        /// <summary>
        /// The user menu definitions of the assembly (at most one), with their metadata; plugins' items are checked at
        /// startup, against the app's.
        /// </summary>
        private static void ValidateUserMenu(AssemblyScan scan, IMetadataProvider metadata,
            List<ConventionViolation> violations)
        {
            if (scan.UserMenuDefinitionTypes.Count < 1) return;

            var (catalog, found) = UserMenuCatalog.Build(scan.UserMenuDefinitionTypes, null);
            violations.AddRange(found);
            violations.AddRange(catalog.GetMetadataViolations(metadata));
        }

        private static bool IsRowDescription(Type type)
        {
            for (var current = type.BaseType; null != current && current != typeof(object); current = current.BaseType)
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(RowDescription<>)) return true;
            return false;
        }

        /// <summary>
        /// A singleton should take only singletons: a scoped or transient service it takes is created once and kept for
        /// the life of the app (the container does not report a transient one). Checks every public constructor of the
        /// singleton services and health checks implemented in the assembly; a parameter whose type has no
        /// <see cref="ServiceAttribute"/> (e.g. an external service) is not checked, as its lifetime is not known here.
        /// </summary>
        private static void ValidateSingletonDependencies(AssemblyScan scan, List<ConventionViolation> violations)
        {
            var singletons = scan.ServiceImplementations.Concat(scan.HealthChecks)
                .Where(s => s.Lifetime == ServiceLifetime.Singleton && null == s.ImplementationInstance);

            foreach (var service in singletons)
                foreach (var constructor in service.ImplementationType.GetConstructors())
                    foreach (var parameter in constructor.GetParameters())
                    {
                        var type = parameter.ParameterType;
                        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                            type = type.GetGenericArguments()[0];

                        var lifetime = type.GetCustomAttribute<ServiceAttribute>()?.Lifetime;
                        if (null != lifetime && lifetime != ServiceLifetime.Singleton)
                            violations.Add(new ConventionViolation(service.ImplementationType,
                                $"constructor parameter {parameter.Name}",
                                $"a singleton takes the {lifetime.Value.ToString().ToLowerInvariant()} service {type}, " +
                                "which is then kept for the life of the app"));
                    }
        }

        private static Type FindRemoteInterface(Type useCaseType, List<ConventionViolation> violations)
        {
            if (useCaseType.IsInterface)
            {
                if (useCaseType.IsDefined(typeof(RemoteServiceAttribute), false)) return useCaseType;

                violations.Add(new ConventionViolation(useCaseType, string.Empty,
                    "is not marked with [UseCase] or [RemoteService]"));
                return null;
            }

            var candidates = useCaseType.GetInterfaces()
                .Where(i => i.IsDefined(typeof(RemoteServiceAttribute), false))
                .ToList();
            candidates = candidates.Where(c => !candidates.Any(o => o != c && c.IsAssignableFrom(o))).ToList();

            if (candidates.Count == 1) return candidates[0];

            violations.Add(new ConventionViolation(useCaseType, string.Empty, candidates.Count == 0
                ? "does not implement a use case interface"
                : "implements more than one use case interface"));
            return null;
        }

        /// <summary>
        /// Checks the authorization attributes of a use case interface, remote or local.
        /// </summary>
        /// <param name="interfaceType">the use case interface</param>
        /// <param name="violations">the list the violations are added to</param>
        private static void ValidateAuthorization(Type interfaceType, List<ConventionViolation> violations)
        {
            var authorize = interfaceType.GetCustomAttribute<AuthorizeAttribute>(false);
            var anonymous = interfaceType.IsDefined(typeof(AllowAnonymousAttribute), false);
            var secondFactorPending = interfaceType.IsDefined(typeof(AllowSecondFactorPendingAttribute), false);
            var adminOnly = interfaceType.IsDefined(typeof(AllowAdminOnlyAttribute), false);
            var attrCount = null == authorize ? 0 : 1;
            if (anonymous) attrCount += 1;
            if (secondFactorPending) attrCount += 1;
            if (adminOnly) attrCount += 1;

            if (attrCount < 1)
            {
                violations.Add(new ConventionViolation(interfaceType, string.Empty,
                    $"declares no authorization: mark it with [{nameof(AuthorizeAttribute).Replace("Attribute", "")}], " +
                    $"[{nameof(AllowAnonymousAttribute).Replace("Attribute", "")}], " +
                    $"[{nameof(AllowSecondFactorPendingAttribute).Replace("Attribute", "")}] or " +
                    $"[{nameof(AllowAdminOnlyAttribute).Replace("Attribute", "")}]"));
                return;
            }

            if (attrCount > 1) violations.Add(new ConventionViolation(interfaceType, string.Empty,
                "declares multiple authorization attributes"));

            if (null == authorize || authorize.PermissionTypes.Count < 1) return;

            var tenantScopedOnly = true;
            foreach (var type in authorize.PermissionTypes)
            {
                if (null == type || !typeof(Permission).IsAssignableFrom(type) || type.IsAbstract
                    || type.ContainsGenericParameters || null == type.GetConstructor(Type.EmptyTypes))
                {
                    violations.Add(new ConventionViolation(interfaceType, "[Authorize]",
                        $"{type?.FullName ?? "null"} is not a concrete {nameof(Permission)} with a public parameterless constructor"));
                    tenantScopedOnly = false;
                    continue;
                }

                try
                {
                    if (!((Permission)Activator.CreateInstance(type)).IsTenantScoped) tenantScopedOnly = false;
                }
                catch (Exception e)
                {
                    violations.Add(new ConventionViolation(interfaceType, "[Authorize]",
                        $"permission {type.FullName} cannot be created: {(e.InnerException ?? e).Message}"));
                    tenantScopedOnly = false;
                }
            }

            if (tenantScopedOnly && !adminOnly && !interfaceType.IsDefined(typeof(TenantScopedAttribute), false))
                violations.Add(new ConventionViolation(interfaceType, "[Authorize]",
                    "is app scoped but requires only tenant scoped permissions, which no one holds outside a tenant " +
                    "(only an admin could invoke it)"));
        }

        /// <summary>
        /// Walks type graphs with its own contract resolver, so that the walk is exactly what the data
        /// portal will serialize (ignored members, converters, DTOs) and nothing is cached afterwards.
        /// </summary>
        private sealed class Walker
        {
            private readonly List<ConventionViolation> _violations;
            private readonly DataPortalContractResolver _resolver = new DataPortalContractResolver();
            private Type _subject;
            private HashSet<Type> _visited;


            public Walker(List<ConventionViolation> violations) => _violations = violations;


            public void ValidateUseCase(Type interfaceType)
            {
                Begin(interfaceType);

                if (interfaceType.ContainsGenericParameters)
                {
                    Fail(string.Empty, "a use case interface cannot be generic; a generic remote method can");
                    return;
                }

                MethodInfo method;
                try
                {
                    method = RemoteUseCaseDescriptor.FindRemoteMethod(interfaceType);
                }
                catch (NotSupportedException ex)
                {
                    Fail(string.Empty, ex.Message);
                    return;
                }

                var parameters = method.GetParameters();
                for (var i = 0; i < parameters.Length; i++)
                {
                    var type = parameters[i].ParameterType;
                    var path = $"parameter {i} ({parameters[i].Name})";

                    if (type == typeof(CancellationToken))
                    {
                        if (i != parameters.Length - 1) Fail(path, "a CancellationToken can only be the last parameter");
                        continue;
                    }
                    if (type.IsByRef) Fail(path, "ref and out parameters cannot cross the data portal");
                    else if (!type.ContainsGenericParameters) ValidateValue(type, path, true);
                }

                if (method.ReturnType.IsGenericType)
                {
                    var resultType = method.ReturnType.GetGenericArguments()[0];
                    if (!resultType.ContainsGenericParameters) ValidateValue(resultType, "result", true);
                }
            }

            public void ValidateLookup(Type lookupType)
            {
                Begin(lookupType);
                ValidateValue(lookupType, "lookup", false);
            }


            private void Begin(Type subject)
            {
                _subject = subject;
                _visited = new HashSet<Type>();
            }

            private void Fail(string path, string message)
                => _violations.Add(new ConventionViolation(_subject, path, message));

            private void ValidateValue(Type type, string path, bool topLevel)
            {
                type = Nullable.GetUnderlyingType(type) ?? type;

                if (typeof(FileContent).IsAssignableFrom(type) || type == typeof(Type)) return;

                if (typeof(Stream).IsAssignableFrom(type))
                {
                    Fail(path, $"a {nameof(Stream)} cannot cross the data portal, use {nameof(FileContent)} instead");
                    return;
                }

                if (type.ContainsGenericParameters) return;

                // domain objects: as their DTO at the top level only
                Type dtoType;
                try
                {
                    dtoType = RemoteValueDescriptor.FindDtoType(type);
                }
                catch (NotSupportedException ex)
                {
                    Fail(path, ex.Message);
                    return;
                }

                // a rich domain object: state tracking and binding; lookups (which are IDomainObject too) are values
                if (null != dtoType || typeof(ITrackState).IsAssignableFrom(type) || typeof(BindableBase).IsAssignableFrom(type))
                {
                    if (!topLevel)
                    {
                        Fail(path, $"domain object {type} is nested in a value; only a top-level parameter or " +
                            "result travels as its DTO");
                        return;
                    }

                    if (null == dtoType)
                    {
                        Fail(path, $"domain object {type} does not implement IDtoSerializable<TDto>, so it cannot cross the data portal");
                        return;
                    }

                    path += $" (as {dtoType.Name})";
                    type = dtoType;
                }

                if (!_visited.Add(type)) return;

                if (type == typeof(object))
                {
                    Fail(path, "an untyped (object) value cannot be deserialized to what was sent");
                    return;
                }

                JsonContract contract;
                try
                {
                    contract = _resolver.ResolveContract(type);
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException
                    || ex is Newtonsoft.Json.JsonException)
                {
                    // e.g. a serialization constructor that is not private, or whose parameters don't match
                    Fail(path, ex.Message);
                    return;
                }

                // a converter decides the JSON itself (e.g. an entity identity)
                if (null != contract.Converter) return;

                switch (contract)
                {
                    case JsonPrimitiveContract _:   // JsonStringContract (a type converter to string) included
                        return;

                    case JsonLinqContract _:
                        Fail(path, "untyped JSON (JToken) is not allowed; declare a type");
                        return;

                    case JsonArrayContract array:
                        if (null == array.CollectionItemType)
                        {
                            Fail(path, "a non-generic collection is untyped; use a generic one");
                            return;
                        }
                        if (array.CreatedType.IsAbstract || array.CreatedType.IsInterface)
                        {
                            Fail(path, $"collection type {type} cannot be created; use an array, List<T> or a generic collection interface");
                            return;
                        }
                        ValidateValue(array.CollectionItemType, path + "[]", false);
                        return;

                    case JsonDictionaryContract dictionary:
                        if (null == dictionary.DictionaryKeyType || null == dictionary.DictionaryValueType)
                        {
                            Fail(path, "a non-generic dictionary is untyped; use a generic one");
                            return;
                        }
                        if (dictionary.CreatedType.IsAbstract || dictionary.CreatedType.IsInterface)
                        {
                            Fail(path, $"dictionary type {type} cannot be created; use Dictionary<TKey, TValue> or a generic dictionary interface");
                            return;
                        }
                        // the key type is checked by the contract resolver itself, which refused the contract above
                        ValidateValue(dictionary.DictionaryValueType, path + "{}", false);
                        return;

                    case JsonObjectContract obj:
                        ValidateObject(type, obj, path);
                        return;

                    default:
                        Fail(path, $"type {type} cannot cross the data portal ({contract.GetType().Name})");
                        return;
                }
            }

            private void ValidateObject(Type type, JsonObjectContract contract, string path)
            {
                if (type.IsInterface || type.IsAbstract)
                {
                    Fail(path, $"{(type.IsInterface ? "interface" : "abstract class")} {type} cannot be " +
                        "deserialized; declare a concrete type");
                    return;
                }

                var constructor = DataPortalContractResolver.GetSerializationConstructor(type);

                var isLookup = null != AssemblyScan.GetLookupEntityType(type);
                if (null == constructor && (isLookup || typeof(QueryResultBase).IsAssignableFrom(type)))
                {
                    Fail(path, $"{(isLookup ? "lookup" : "query result")} {type} has no constructor marked with " +
                        "[SerializationConstructor]");
                }
                else if (null == constructor && !type.IsValueType && !CanCreate(type))
                {
                    Fail(path, $"{type} has neither a public parameterless constructor nor a [SerializationConstructor]");
                }

                foreach (var property in contract.Properties.Where(p => !p.Ignored && null != p.PropertyType))
                {
                    ValidateValue(property.PropertyType, $"{path}.{property.PropertyName}", false);
                }
            }

            /// <summary>
            /// Whether Json.NET can create the type without a serialization constructor: a public parameterless
            /// constructor, or a single public constructor (which it then uses).
            /// </summary>
            private static bool CanCreate(Type type)
            {
                var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public);
                return constructors.Any(c => c.GetParameters().Length == 0) || constructors.Length == 1;
            }
        }
    }
}
