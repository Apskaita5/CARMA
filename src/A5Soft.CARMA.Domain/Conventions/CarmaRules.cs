using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// The names of the framework's convention rules (<see cref="IConventionRule.Name"/>), e.g. to suppress one where it
    /// does not apply (<see cref="SuppressConventionAttribute"/>), to disable one (<see cref="ConventionOptions.Disabled"/>)
    /// or to pick one's violations from a report (<see cref="ConventionReport.For"/>). The application layer's rules are
    /// listed too, so that a domain assembly can name them. Each name documents what the rule checks, where it runs and
    /// how serious it is, how to fix a violation, and whether and how it can be excused.
    /// </summary>
    /// <remarks>
    /// <para>Where a rule runs: <b>unit tests</b> (<c>CarmaConventions.Validate</c>, <see cref="DomainConventions.Validate(Assembly, ConventionOptions)"/>),
    /// <b>startup</b> (over every plugin, by the IoC manager), or <b>a container</b> (<c>CarmaConventions.ValidateContainer</c>,
    /// over the app's built container).</para>
    /// <para>The security rules (<see cref="SecurityRules"/>) cannot be disabled, and only the app's own code can
    /// suppress them: a plugin's suppression is ignored, and is an error in its unit tests.</para>
    /// </remarks>
    public static class CarmaRules
    {
        #region Security

        /// <summary>
        /// <para><b>Checks:</b> every use case interface, remote or local, declares exactly one authorization
        /// ([Authorize], [AllowAnonymous], [AllowSecondFactorPending] or [AllowAdminOnly]); each permission type is a
        /// concrete permission with a public parameterless constructor; an app scoped use case does not require only
        /// tenant scoped permissions (which no one holds outside a tenant).</para>
        /// <para><b>Runs:</b> unit tests and startup; an error; a security rule.</para>
        /// <para><b>Fix:</b> add the one authorization attribute the use case needs; mark the use case [TenantScoped] if
        /// it requires tenant scoped permissions.</para>
        /// <para><b>Excuse:</b> on the use case interface, in the app's code only; never disabled.</para>
        /// </summary>
        public const string Authorization = "Carma.Authorization";

        /// <summary>
        /// <para><b>Checks:</b> a local use case has no [RemoteMethod], so it is never called through the data portal
        /// (where it would run without the remote checks).</para>
        /// <para><b>Runs:</b> unit tests and startup; an error; a security rule.</para>
        /// <para><b>Fix:</b> remove [RemoteMethod], or make it a remote use case ([UseCase]).</para>
        /// <para><b>Excuse:</b> on the use case interface, in the app's code only; never disabled.</para>
        /// </summary>
        public const string LocalUseCase = "Carma.LocalUseCase";

        /// <summary>
        /// <para><b>Checks:</b> a singleton service or health check takes only singletons: a scoped or transient service
        /// it takes (directly, or through <c>IEnumerable&lt;T&gt;</c>, <c>Lazy&lt;T&gt;</c> or <c>Func&lt;T&gt;</c>) is
        /// created once and kept for the life of the app, so one user's or tenant's service serves everyone. A parameter
        /// of a type without [Service] is not checked.</para>
        /// <para><b>Runs:</b> unit tests and startup; an error; a security rule.</para>
        /// <para><b>Fix:</b> make the service scoped, or take what it needs as a method argument.</para>
        /// <para><b>Excuse:</b> on the constructor (or the service class), in the app's code only, e.g. where a
        /// <c>Func&lt;T&gt;</c> is called per use and never kept; never disabled.</para>
        /// </summary>
        public const string SingletonDependencies = "Carma.SingletonDependencies";

        #endregion

        #region Use cases

        /// <summary>
        /// <para><b>Checks:</b> [LocalMethod] (the method actions invoke) only on a local use case, at most one, returning
        /// a task, with at most a last cancellation token besides its arguments. Nothing is compiled.</para>
        /// <para><b>Runs:</b> unit tests and startup; an error.</para>
        /// <para><b>Fix:</b> move [LocalMethod] to the one method of a local use case, and make it return
        /// <c>Task</c> or <c>Task&lt;T&gt;</c>.</para>
        /// <para><b>Excuse:</b> on the method or the use case interface.</para>
        /// </summary>
        public const string LocalMethodShape = "Carma.LocalMethodShape";

        /// <summary>
        /// <para><b>Checks:</b> the [LocalMethod] of a local use case compiles into its invoker.</para>
        /// <para><b>Runs:</b> unit tests (it compiles); an error.</para>
        /// <para><b>Fix:</b> as the message tells (a defect of the method's shape is reported by
        /// <see cref="LocalMethodShape"/> instead).</para>
        /// <para><b>Excuse:</b> on the method or the use case interface.</para>
        /// </summary>
        public const string LocalMethodInvoker = "Carma.LocalMethodInvoker";

        /// <summary>
        /// <para><b>Checks:</b> a remote use case interface is not generic and has exactly one [RemoteMethod] returning
        /// <c>Task</c> or <c>Task&lt;T&gt;</c>, with a cancellation token only as its last parameter and no ref or out
        /// parameter. Checking one use case, a type that is no remote use case is reported here too.</para>
        /// <para><b>Runs:</b> unit tests and startup; an error.</para>
        /// <para><b>Fix:</b> as the message tells; a use case with two remote methods is two use cases.</para>
        /// <para><b>Excuse:</b> on the method or the use case interface.</para>
        /// </summary>
        public const string UseCaseSignature = "Carma.UseCaseSignature";

        /// <summary>
        /// <para><b>Checks:</b> every parameter and the result of a remote method can cross the data portal, at any
        /// depth, as it will actually be serialized: no untyped values (<c>object</c>, JToken, non-generic collections),
        /// no abstract or interface types, no streams (use FileContent), domain objects only at the top level and as
        /// their DTOs, constructors Json.NET can use.</para>
        /// <para><b>Runs:</b> unit tests (it builds Json contracts, costly); an error.</para>
        /// <para><b>Fix:</b> declare a concrete type; move a nested domain object to a DTO.</para>
        /// <para><b>Excuse:</b> on the property at fault (deep in a DTO), on the DTO type (its properties), or on the
        /// remote method or use case interface (everything it takes and returns).</para>
        /// </summary>
        public const string WireSerializability = "Carma.WireSerializability";

        /// <summary>
        /// <para><b>Checks:</b> every lookup can cross the data portal, at any depth, as <see cref="WireSerializability"/>
        /// checks a use case's values.</para>
        /// <para><b>Runs:</b> unit tests (costly); an error.</para>
        /// <para><b>Fix:</b> as the message tells; a lookup has a [SerializationConstructor].</para>
        /// <para><b>Excuse:</b> on the property at fault or on the lookup.</para>
        /// </summary>
        public const string LookupShape = "Carma.LookupShape";

        #endregion

        #region Types

        /// <summary>
        /// <para><b>Checks:</b> an identity type (deriving from CarmaIdentity) has a private [SerializationConstructor]
        /// and no writable field.</para>
        /// <para><b>Runs:</b> unit tests and startup; an error.</para>
        /// <para><b>Fix:</b> as the message tells.</para>
        /// <para><b>Excuse:</b> on the identity type (not advisable: the data portal relies on it).</para>
        /// </summary>
        public const string IdentityType = "Carma.IdentityType";

        /// <summary>
        /// <para><b>Checks:</b> every concrete entity, lookup, query result and query result item overrides
        /// <c>ToString()</c> (itself or through a base) with a short localized description, which the actions fill
        /// <c>{0}</c> of their texts with and the GUI shows.</para>
        /// <para><b>Runs:</b> unit tests and startup; an error.</para>
        /// <para><b>Fix:</b> override <c>ToString()</c>, e.g. in the app's base class.</para>
        /// <para><b>Excuse:</b> on the type, e.g. one never shown to a user.</para>
        /// </summary>
        public const string EntityToString = "Carma.EntityToString";

        /// <summary>
        /// <para><b>Checks:</b> a query result item (a row) has no public setter: a row is replaced by a new one, never
        /// changed in place.</para>
        /// <para><b>Runs:</b> unit tests and startup; an error.</para>
        /// <para><b>Fix:</b> make the setter protected (the ORM sets it by inheritance), or private.</para>
        /// <para><b>Excuse:</b> on the property, or on the row type (all its properties).</para>
        /// </summary>
        public const string QueryRowImmutable = "Carma.QueryRowImmutable";

        /// <summary>
        /// <para><b>Checks:</b> a scoped or transient service (a use case among them) does not take the ILogger singleton
        /// alongside the scope's IAuthenticationStateProvider or an IApplicationContext, whose logger adds the session id
        /// to every entry.</para>
        /// <para><b>Runs:</b> unit tests; a warning.</para>
        /// <para><b>Fix:</b> log through <c>IAuthenticationStateProvider.Logger</c> (or <c>IApplicationContext.Logger</c>).</para>
        /// <para><b>Excuse:</b> on the constructor or the service class.</para>
        /// </summary>
        public const string SessionLogging = "Carma.SessionLogging";

        #endregion

        #region Metadata and resources

        /// <summary>
        /// <para><b>Checks:</b> the metadata declarations of every type and enum: resources declared where keys are used,
        /// data kinds compatible with their properties, round orders and line counts in range, list columns only on list
        /// items, [VisibleWhen] and [LookupDisplay] naming fit properties, allowed values rules only on lookups and enums,
        /// no metadata attributes where metadata is ignored, no DataAnnotations' DisplayAttribute, no description
        /// inherited ambiguously.</para>
        /// <para><b>Runs:</b> unit tests; an error. The same checks run when a type's metadata is built, and throw.</para>
        /// <para><b>Fix:</b> as the message tells.</para>
        /// <para><b>Excuse:</b> on the property or the type (in unit tests only: building the metadata still throws).</para>
        /// </summary>
        public const string DomainMetadata = "Carma.DomainMetadata";

        /// <summary>
        /// <para><b>Checks:</b> the confirmation question, bulk confirmation question and success message of every use
        /// case are, in every culture checked, well-formed format strings filling at most <c>{0}</c>.</para>
        /// <para><b>Runs:</b> unit tests; an error.</para>
        /// <para><b>Fix:</b> fix the resource text; double literal braces.</para>
        /// <para><b>Excuse:</b> on the use case interface.</para>
        /// </summary>
        public const string MetadataTextFormat = "Carma.MetadataTextFormat";

        /// <summary>
        /// <para><b>Checks:</b> every resource type an assembly declares is valid, and the texts each key requires exist in
        /// every culture checked (a culture with satellite resources has every entry translated).</para>
        /// <para><b>Runs:</b> unit tests; an error.</para>
        /// <para><b>Fix:</b> add the missing entries.</para>
        /// <para><b>Excuse:</b> on the property, method, enum value or type declaring the key.</para>
        /// </summary>
        public const string ResourceKeys = "Carma.ResourceKeys";

        /// <summary>
        /// <para><b>Checks:</b> no display text of the resources is orphaned: an entry named as a key and a known member
        /// (e.g. <c>Client_Code_Name</c>) whose key no metadata attribute of the assemblies checked together uses. A
        /// plugin's own resources only (not the host's it falls back to).</para>
        /// <para><b>Runs:</b> unit tests; a warning. Check every assembly of the app in one run, or an assembly's keys
        /// used only by the others are reported.</para>
        /// <para><b>Fix:</b> remove the entry, or the typo in the key.</para>
        /// <para><b>Excuse:</b> per resource type in the options (<see cref="ConventionOptions.Suppress"/>); an app with
        /// several resource libraries disables the rule.</para>
        /// </summary>
        public const string ResourceUsage = "Carma.ResourceUsage";

        #endregion

        #region Navigation

        /// <summary>
        /// <para><b>Checks:</b> every check of the action catalog over an assembly's action declarations (with the row
        /// descriptions of the assemblies it references), and their confirmations against the metadata.</para>
        /// <para><b>Runs:</b> unit tests; an error. At startup the catalog itself checks the app and every plugin.</para>
        /// <para><b>Fix:</b> as the message tells.</para>
        /// <para><b>Excuse:</b> on the declaration type (in unit tests only: startup still refuses).</para>
        /// </summary>
        public const string Actions = "Carma.Actions";

        /// <summary>
        /// <para><b>Checks:</b> no two forms of an assembly serve a use case as the same kind, and a form serves only use
        /// case interfaces.</para>
        /// <para><b>Runs:</b> unit tests; an error. At startup the form registry itself checks the app and every plugin.</para>
        /// <para><b>Fix:</b> as the message tells.</para>
        /// <para><b>Excuse:</b> on the form type (in unit tests only: startup still refuses).</para>
        /// </summary>
        public const string Forms = "Carma.Forms";

        /// <summary>
        /// <para><b>Checks:</b> an assembly defines at most one user menu, and it passes every check of the user menu
        /// catalog (use cases, arguments, the tenants query, no tenant scoped items) and its confirmations against the
        /// metadata.</para>
        /// <para><b>Runs:</b> unit tests; an error. At startup the catalog itself checks the app and the plugins' items.</para>
        /// <para><b>Fix:</b> as the message tells.</para>
        /// <para><b>Excuse:</b> on the definition type (in unit tests only: startup still refuses).</para>
        /// </summary>
        public const string UserMenu = "Carma.UserMenu";

        #endregion

        #region Plugins and containers

        /// <summary>
        /// <para><b>Checks:</b> a plugin checked as its host accepts it at startup (<see cref="ConventionOptions.AsPlugin"/>):
        /// its parts, no identity type or user menu definition of its own, no wire name the host or the framework has,
        /// valid overrides of the host's services (in both build configurations), at most one valid menu part, and its
        /// forms, actions and user menu items against the host's.</para>
        /// <para><b>Runs:</b> unit tests, in a plugin's own, given its host; an error. Startup checks the same, and
        /// refuses the plugin.</para>
        /// <para><b>Fix:</b> as the message tells.</para>
        /// <para><b>Excuse:</b> none that helps: startup still refuses.</para>
        /// </summary>
        public const string PluginAcceptance = "Carma.PluginAcceptance";

        /// <summary>
        /// <para><b>Checks:</b> every service registered by the IoC manager can be resolved from the app's container:
        /// every singleton from the container, every scoped and transient one in a scope of a made-up administrator
        /// (in a test tenant holding every plugin it can, for a tenant based app); its constructor does not throw.</para>
        /// <para><b>Runs:</b> over a container; an error.</para>
        /// <para><b>Fix:</b> register what is missing; fix the constructor.</para>
        /// <para><b>Excuse:</b> on the service interface or implementation, e.g. one that needs a real tenant.</para>
        /// </summary>
        public const string ServiceResolution = "Carma.ServiceResolution";

        /// <summary>
        /// <para><b>Checks:</b> the app's main menu builds, in every culture checked, for a made-up administrator (texts,
        /// plugin groups, placements).</para>
        /// <para><b>Runs:</b> over a container; an error.</para>
        /// <para><b>Fix:</b> as the message tells, e.g. add a missing menu text.</para>
        /// <para><b>Excuse:</b> on the app's main menu provider.</para>
        /// </summary>
        public const string MainMenuBuild = "Carma.MainMenuBuild";

        /// <summary>
        /// <para><b>Checks:</b> the user menu builds, in every culture checked, for a made-up administrator.</para>
        /// <para><b>Runs:</b> over a container; an error.</para>
        /// <para><b>Fix:</b> as the message tells.</para>
        /// <para><b>Excuse:</b> on the user menu provider.</para>
        /// </summary>
        public const string UserMenuBuild = "Carma.UserMenuBuild";

        /// <summary>
        /// <para><b>Checks:</b> the app's exception factory, probed with made-up arguments: every member returns an
        /// exception with a message, and ServiceUnavailable keeps the thrown exception as its inner exception (without
        /// it, retries and the transient stop of repeated actions break).</para>
        /// <para><b>Runs:</b> over a factory instance or a container; an error.</para>
        /// <para><b>Fix:</b> as the message tells.</para>
        /// <para><b>Excuse:</b> on the member of the factory, or the factory class.</para>
        /// </summary>
        public const string ExceptionFactory = "Carma.ExceptionFactory";

        #endregion

        #region Suppressions

        /// <summary>
        /// <para><b>Checks:</b> every suppression (<see cref="SuppressConventionAttribute"/>,
        /// <see cref="ConventionOptions.Suppress"/>) names a known rule, states a justification, and, for a rule run,
        /// suppresses something; so that none outlives the code it excused. Not a rule of its own: the run checks it after
        /// the rules. A plugin's suppression of a security rule is reported as an error of that rule instead.</para>
        /// <para><b>Runs:</b> unit tests; a warning.</para>
        /// <para><b>Fix:</b> remove the suppression, or fix its rule's name or justification.</para>
        /// <para><b>Excuse:</b> disabled only.</para>
        /// </summary>
        public const string UnusedSuppression = "Carma.UnusedSuppression";

        #endregion


        /// <summary>
        /// Gets the names of the security rules: <see cref="Authorization"/>, <see cref="LocalUseCase"/> and
        /// <see cref="SingletonDependencies"/>. They cannot be disabled, and a plugin cannot suppress them.
        /// </summary>
        public static IReadOnlyCollection<string> SecurityRules { get; } = new HashSet<string>(
            new[] { Authorization, LocalUseCase, SingletonDependencies }, StringComparer.OrdinalIgnoreCase);

        /// <summary>Gets the names of every framework rule (the constants of this class).</summary>
        internal static IReadOnlyCollection<string> All { get; } = new HashSet<string>(typeof(CarmaRules)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()), StringComparer.OrdinalIgnoreCase);


        /// <summary>
        /// Gets whether a rule is a security rule (<see cref="SecurityRules"/>).
        /// </summary>
        /// <param name="rule">the rule's name, compared ignoring case</param>
        public static bool IsSecurity(string rule) => null != rule && SecurityRules.Contains(rule);
    }
}
