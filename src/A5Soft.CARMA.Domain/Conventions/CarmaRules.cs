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

        /// <summary>
        /// <para><b>Checks:</b> domain objects, DTOs, lookups and query results (and their items) hold no shared mutable
        /// state: every static field is readonly, of an immutable type (a primitive, string, decimal, date and time, Guid,
        /// enum, identity, delegate, an immutable collection, or a read-only collection interface of immutable values).
        /// Constants are fine.</para>
        /// <para><b>Runs:</b> unit tests and startup; an error; a security rule: on a server, a static is shared by every
        /// user and tenant.</para>
        /// <para><b>Fix:</b> make it an instance field, a constant, or a readonly field of an immutable type; keep a
        /// cache in a scoped service (or the lookup cache).</para>
        /// <para><b>Excuse:</b> on the field or the type, in the app's code only, e.g. a thread-safe cache of reflection
        /// data that holds nothing of a user or tenant; never disabled.</para>
        /// </summary>
        public const string NoStaticDomainState = "Carma.NoStaticDomainState";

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

        /// <summary>
        /// <para><b>Checks:</b> a repository interface ([Repository]) is a service ([Service]) of methods only, each
        /// returning <c>Task</c> or <c>Task&lt;T&gt;</c>, with a cancellation token only as its last parameter, no ref
        /// or out parameters and no generic methods; its parameters and results hold no domain object (DTOs only), no
        /// domain context or provider, no deferred query (IQueryable), expression, delegate, stream (use FileContent) or
        /// untyped value (object). In unit tests, they are also walked as serialized, at any depth, as a use case's are
        /// (<see cref="WireSerializability"/>), but no domain object is allowed anywhere. A service interface named
        /// <c>…Repository</c> that is not marked is a warning: its shape is not checked.</para>
        /// <para><b>Runs:</b> unit tests (all) and startup (the signatures, without the walk); an error, the unmarked
        /// repository a warning.</para>
        /// <para>Documented only: a repository returns a lookup or a query result built through a derived class of its
        /// own, which sets the protected setters (see <see cref="ReadOnlyShape"/>).</para>
        /// <para><b>Fix:</b> take and return the entity's DTO, a POCO or primitives; materialize queries; mark the
        /// repository.</para>
        /// <para><b>Excuse:</b> on the method or the repository interface.</para>
        /// </summary>
        public const string RepositoryShape = "Carma.RepositoryShape";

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
        /// <para>Documented only: the description holds no personal or secret data (a document number or a name a
        /// user sees anyway, not a personal code, an amount owed or a password): the framework's exception messages
        /// include it (e.g. a list's <c>Child {child} belongs to another parent</c>), and they reach logs and
        /// clients.</para>
        /// </summary>
        public const string EntityToString = "Carma.EntityToString";

        /// <summary>
        /// <para><b>Checks:</b> client caching is used where it works. [ClientCacheLifetime] is on a lookup or a
        /// singleton lookup (<see cref="SingletonLookupBase{TSingleton}"/>) only: no other query result is cached, so on
        /// one it means nothing. A singleton lookup is fetched by a <c>SingletonLookupUseCaseBase</c>, never by a query
        /// use case base (<c>QueryUseCaseBase</c>, <c>QueryWithCriteriaUseCaseBase</c>), which neither caches it nor
        /// drops it when the singleton changes. Every singleton lookup's domain singleton has an update use case deriving
        /// from <c>UpdateSingletonUseCaseBase</c>, which drops the cached view when the singleton changes; and every
        /// cached lookup's entity is created, updated or deleted by a use case deriving from <c>CreateEntityUseCaseBase</c>,
        /// <c>UpdateEntityUseCaseBase</c>, <c>DeleteEntityUseCaseBase</c> or <c>UpdateSingletonUseCaseBase</c>, itself
        /// or as a child entity of the entity changed (<see cref="Reflection.DomainTypes.GetChildEntityTypes"/>);
        /// without one, the cached value is dropped only when it expires (a warning). An override of
        /// <c>InvalidateClientCache</c> in such a use case calls the base, which drops the entity's values and its
        /// child entities' (a warning, read from IL). Child entities are found by the declared types of the child
        /// fields: a lookup over a subclass child is not dropped with its parent (the missing use case warning names
        /// it).</para>
        /// <para><b>Runs:</b> unit tests (the use cases are looked for in the assemblies checked); the attribute and the
        /// query use case an error, the missing update use case and the override without the base call a
        /// warning.</para>
        /// <para><b>Fix:</b> remove the attribute, or make the result a singleton lookup fetched by a
        /// <c>SingletonLookupUseCaseBase</c>; change the entity or the singleton through the use case bases (or drop
        /// the cached values in your own: <c>Context.ClientCache.InvalidateEntity(typeof(TEntity))</c>); turn caching off
        /// for a lookup changed elsewhere only (<c>[ClientCacheLifetime(0)]</c>); call <c>base.InvalidateClientCache()</c>
        /// in an override; drop a subclass child's lookups in the override
        /// (<c>Context.ClientCache.InvalidateEntity(typeof(CashPayment))</c>).</para>
        /// <para><b>Excuse:</b> on the type.</para>
        /// </summary>
        public const string ClientCaching = "Carma.ClientCaching";

        /// <summary>
        /// <para><b>Checks</b> (reading IL): every lookup a use case fetches (<c>FetchLookupAsync&lt;TLookup, TEntity&gt;</c>,
        /// in the use case class, its base classes outside the framework, and their async methods and lambdas) is listed
        /// in its interface's <c>[UseCase(LookupTypes = ...)]</c>, which the lookup service requires (an error); a listed
        /// lookup the use case never fetches is a warning. A use case that fetches a lookup of a generic type (e.g. in an
        /// app-level base class) is not checked: which lookup it is cannot be known. Documented only: a use case fetches
        /// lookups through <c>FetchLookupAsync</c> only, never by calling the lookup service itself, which the rule
        /// cannot see.</para>
        /// <para><b>Runs:</b> unit tests; an error, or a warning.</para>
        /// <para><b>Fix:</b> list the lookup in the use case interface's [UseCase]; remove a lookup it does not use.</para>
        /// <para><b>Excuse:</b> on the use case class.</para>
        /// </summary>
        public const string LookupDeclared = "Carma.LookupDeclared";

        /// <summary>
        /// <para><b>Checks:</b> a scoped or transient service (a use case among them) does not take the ILogger singleton
        /// alongside the scope's IAuthenticationStateProvider or an IApplicationContext, whose logger adds the session id
        /// to every entry.</para>
        /// <para><b>Runs:</b> unit tests; a warning.</para>
        /// <para><b>Fix:</b> log through <c>IAuthenticationStateProvider.Logger</c> (or <c>IApplicationContext.Logger</c>).</para>
        /// <para><b>Excuse:</b> on the constructor or the service class.</para>
        /// </summary>
        public const string SessionLogging = "Carma.SessionLogging";

        /// <summary>
        /// <para><b>Checks:</b> use cases, domain objects, lookups, query results (and their items) and repositories
        /// read the current time from the app's clock (<see cref="IClock"/>), never directly from DateTime.Now,
        /// DateTime.Today, DateTime.UtcNow, DateTimeOffset.Now or DateTimeOffset.UtcNow (read from IL, the lambdas and
        /// async methods of the type included; the framework's own types are not checked).</para>
        /// <para><b>Runs:</b> unit tests; a warning: a test cannot fix such a time, and DateTime.Today is the
        /// machine's date, not the business's.</para>
        /// <para><b>Fix:</b> read the context's <see cref="IDomainContext.Clock"/>, or take <see cref="IClock"/> by
        /// constructor (a repository, a rule, a service).</para>
        /// <para><b>Excuse:</b> on the method or the type, e.g. where the machine's time is meant (a technical
        /// timestamp of a log).</para>
        /// </summary>
        public const string SystemClock = "Carma.SystemClock";

        #endregion

        #region Metadata and resources

        /// <summary>
        /// <para><b>Checks:</b> the metadata declarations of every type and enum: resources declared where keys are used,
        /// data kinds compatible with their properties, round orders and line counts in range, list columns only on list
        /// items, [VisibleWhen] and [LookupDisplay] naming fit properties, allowed values rules only on lookups and enums,
        /// common rules only on properties of the types they handle and naming fit properties (reference, enabled,
        /// person and country properties), key references only on key types, entity rules naming fit properties (enabled,
        /// related) and property rules naming fit related properties, no write-only properties, no hidden properties or
        /// methods (a public property, or a public instance method of the same parameters, declared again with new, by
        /// a class or an interface; those of the framework's base classes and of object included),
        /// no metadata attributes where metadata is ignored, no DataAnnotations' DisplayAttribute, no
        /// description inherited ambiguously.</para>
        /// <para><b>Runs:</b> unit tests; an error. The same checks run when a type's metadata is built, and throw.</para>
        /// <para><b>Fix:</b> as the message tells.</para>
        /// <para><b>Excuse:</b> on the property or the type (in unit tests only: building the metadata still throws).</para>
        /// </summary>
        public const string DomainMetadata = "Carma.DomainMetadata";

        /// <summary>
        /// <para><b>Checks:</b> metadata declarations that work but do less than they seem to: a required rule on a
        /// non-nullable bool, enum, Guid (not a key reference), TimeSpan, DateTimeOffset or char, where every value is
        /// meaningful so it can never fail; a rule attribute that may be declared once only (AllowMultiple = false) more
        /// than once on a property, by being declared again on an interface or a base class,
        /// where every one runs; [MethodDescription] on a non-public or static method, which metadata never reads; an
        /// entity rule that declares no RelatedProperties, which runs again on every property change (every keystroke
        /// of a bound GUI).</para>
        /// <para><b>Runs:</b> unit tests; a warning.</para>
        /// <para><b>Fix:</b> make the property nullable or use a range or sanity rule; keep one declaration of the
        /// rule; describe a public instance method, or remove the attribute; list the properties an entity rule
        /// reads in its RelatedProperties.</para>
        /// <para><b>Excuse:</b> on the property, the method or the type.</para>
        /// </summary>
        public const string DomainMetadataHints = "Carma.DomainMetadataHints";

        /// <summary>
        /// <para><b>Checks:</b> every rule interface named by the rule attributes (property and entity rules) of the
        /// checked domain types has an implementation among the checked types or the framework's.</para>
        /// <para><b>Runs:</b> unit tests; an error: without one, an entity fails when it is first created. Every use is
        /// reported (each type and property naming the rule), so a suppression excuses its own use only.</para>
        /// <para><b>Fix:</b> derive the app's implementation (e.g. from the matching CommonRules base); check the
        /// assembly that holds it together with the domain assembly.</para>
        /// <para><b>Excuse:</b> on the property or the type, e.g. where the implementation lives in an assembly that is
        /// not checked.</para>
        /// </summary>
        public const string RulesImplemented = "Carma.RulesImplemented";

        /// <summary>
        /// <para><b>Checks:</b> the app's validation rule implementations keep no state: no instance or static fields
        /// that are not readonly.</para>
        /// <para><b>Runs:</b> unit tests; a warning: a rule is shared by every entity, user and thread of its lifetime
        /// (a singleton, or a scope).</para>
        /// <para><b>Fix:</b> make the field readonly (set in the constructor), or keep the value in a local.</para>
        /// <para><b>Excuse:</b> on the field or the type, e.g. a thread safe cache.</para>
        /// </summary>
        public const string StatelessRules = "Carma.StatelessRules";

        /// <summary>
        /// <para><b>Checks:</b> every settable string property with metadata of a domain object has [MaxLength] or
        /// [ExactLength].</para>
        /// <para><b>Runs:</b> unit tests; a warning: a value longer than the storage holds fails only when it is
        /// saved.</para>
        /// <para><b>Fix:</b> add [MaxLength] with the storage's limit (an app level constant).</para>
        /// <para><b>Excuse:</b> on the property or the type, e.g. text stored without a limit.</para>
        /// </summary>
        public const string UnboundedText = "Carma.UnboundedText";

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

        #region Domain objects

        /// <summary>
        /// <para><b>Checks:</b> a field marked [ChildField] is a domain object's, names a property of the type that can
        /// return it, and is of a trackable type (ITrackState, INotifyPropertyChanged, IBindingList or
        /// INotifyCollectionChanged); a property has one child field; and every instance field of a domain object that
        /// holds a stateful child (ITrackState: a domain object, a DomainBindingList) is marked [ChildField], or its
        /// changes, validity and dirtiness do not cascade to the parent. In unit tests also: a child list created
        /// with its parent, <c>new DomainBindingList&lt;T&gt;(this, "Name", context)</c>, and stored in a child field
        /// right away, is given the field's property name (a name given by a literal or nameof; a computed name,
        /// or a list stored through a local or a method, is not checked); a new stateful object (a domain object, a
        /// list) stored in a field right away is stored in a child field declared by the child's type; and a constructor
        /// that assigns a child field directly calls RegisterCurrentChildValues after the last such assignment.</para>
        /// <para><b>Runs:</b> unit tests and startup (the list names, new children and registration in unit tests only:
        /// they read IL); an error. A
        /// duplicate child field also throws when the type is first created; a list name the parent has no property of
        /// throws when the list is created.</para>
        /// <para><b>Fix:</b> mark the field <c>[ChildField(nameof(Property))]</c>, or correct the property's name or
        /// type; create the list with <c>nameof(Property)</c> of its field's property; declare a child field by the
        /// child's type; call RegisterCurrentChildValues at the end of the constructor.</para>
        /// <para><b>Excuse:</b> on the field or the type.</para>
        /// </summary>
        public const string ChildFields = "Carma.ChildFields";

        /// <summary>
        /// <para><b>Checks:</b> the shape of lookups and query results (outside the framework). Constructors: not sealed,
        /// no public constructor, a protected parameterless one (for the repository's derived class) and a private
        /// [SerializationConstructor]. Members: no public fields, no public setters; a lookup's every property has a
        /// protected setter (a lookup has no calculated properties). Stored values: every property holding a value of
        /// its own (a non-public setter, a getter-only auto-property, in unit tests also a getter returning a single
        /// field, read from IL) has a serialization constructor parameter of the same name and type, or the value is
        /// lost on the way. The repository's derived class (a type deriving from a concrete lookup or query result,
        /// with no serialization constructor of its own) declares no public members of its own; any other type deriving
        /// from a concrete lookup or query result (one that crosses the wire as itself) is an error: a variant shares an
        /// abstract base with it. Nested lookups: a lookup holds its own entity's data, so a lookup it holds (on its own
        /// or in a collection) is one of a child entity of its entity (e.g. the rates of a tax); another entity is
        /// referred to by its identity (query results are allowed). Shared values: the properties of a lookup or a
        /// singleton lookup, and of the query results either refers to, are immutable values, lookups, query results,
        /// or read-only collection interfaces or immutable collections of such (<c>IReadOnlyList&lt;T&gt;</c>,
        /// <c>ImmutableArray&lt;T&gt;</c>, never a List or an array): the client caches and shares them. A non-public
        /// property is a helper, like a method, and is not checked.</para>
        /// <para><b>Runs:</b> unit tests and startup (the getters' IL in unit tests only); an error. The data portal
        /// also refuses a type whose stored property has no serialization constructor parameter, when the type is
        /// first serialized.</para>
        /// <para>Documented only: a lookup holds only its entity's own data (usually its own table), never facts joined
        /// from other entities' tables such as IsUsed; a query result's calculated values are filled by the repository
        /// (e.g. in <see cref="QueryResultBase.CalculateSubtotals"/>) from the result's own values; a lookup list is the
        /// same for every use case requesting it (see <see cref="LookupBase{T}"/>); Match never throws.</para>
        /// <para><b>Fix:</b> as the message tells: a protected setter; a constructor parameter; a read-only collection
        /// interface; a method instead of a calculated lookup property.</para>
        /// <para><b>Excuse:</b> on the member or the type.</para>
        /// </summary>
        public const string ReadOnlyShape = "Carma.ReadOnlyShape";

        /// <summary>
        /// <para><b>Checks:</b> a domain object is not [Serializable], has no public instance fields and no
        /// auto-properties with a settable (non-private) accessor, which bypass tracking; a concrete one derives from
        /// <c>DomainObject&lt;T&gt;</c> with <c>T</c> the type itself; one with a DTO has a constructor
        /// <c>(TDto, IDomainContext)</c>, and its DTO a public parameterless constructor (or a [SerializationConstructor])
        /// and a constructor taking the domain object.</para>
        /// <para><b>Runs:</b> unit tests and startup; an error.</para>
        /// <para><b>Fix:</b> as the message tells: a private backing field behind a tracked property; the missing
        /// constructor.</para>
        /// <para><b>Excuse:</b> on the member or the type.</para>
        /// </summary>
        public const string DomainObjectShape = "Carma.DomainObjectShape";

        /// <summary>
        /// <para><b>Checks</b> (by the setters' IL): every non-private property setter of a domain object calls a value
        /// setter (<c>Set…PropertyValue</c>, <c>SetObjectPropertyValue</c>, <c>ApplyValue</c>) or
        /// <c>PropertyHasChanged</c>, <c>PropertiesHaveChanged</c> or <c>MarkDirty</c>, directly or through a method of
        /// the type (a few levels deep); a value setter is passed the property's own name (when passed as a literal),
        /// and the field its getter returns (when the getter returns a single field); a child property (its field marked
        /// [ChildField]) is set by <c>SetChildPropertyValue</c>, and a generic setter (<c>SetObjectPropertyValue</c>,
        /// <c>ApplyValue</c>) is never given a child or a lookup type, nor an identity
        /// (<c>DomainEntityIdentity&lt;T&gt;</c>) to <c>SetObjectPropertyValue</c>, which compares by instance; the
        /// round order passed to a decimal, double or float setter as a constant (<c>digits</c>) is the one the
        /// property's [DataKind] declares. Also, a warning: in every method of a domain object, the result of
        /// <c>SuspendValidation()</c> or <c>SuspendBindings()</c> is disposed in a finally block (a using statement),
        /// not dropped, stored or passed on (returning it is fine): a suspension never disposed leaves the object
        /// without validation or notifications for good.</para>
        /// <para><b>Runs:</b> unit tests; an error (the suspensions a warning). A heuristic: it reads what the setter
        /// calls, not what it means.</para>
        /// <para>Documented only: a post processing action calls <c>PropertyHasChanged</c> or
        /// <c>PropertiesHaveChanged</c> (the setter calls neither when given one); a setter written by hand goes
        /// through <c>ApplyValue</c>, or calls <c>CanWriteProperty</c> before changing the field (see the remarks of
        /// the string value setter).</para>
        /// <para><b>Fix:</b> set the value through its value setter, the property's own field and name, with the
        /// property's round order; dispose a suspension with a using statement.</para>
        /// <para><b>Excuse:</b> on the property or the type, e.g. a property of transient UI state that is not
        /// stored.</para>
        /// </summary>
        public const string TrackedSetters = "Carma.TrackedSetters";

        /// <summary>
        /// <para><b>Checks:</b> the DTO of every domain object (<c>DomainObject&lt;T, TDto&gt;</c>) is walked as
        /// serialized, at any depth, as a use case's values are (<see cref="WireSerializability"/>), but no domain object
        /// is allowed anywhere: a DTO holds DTOs, POCOs and primitives only.</para>
        /// <para><b>Runs:</b> unit tests; an error.</para>
        /// <para><b>Fix:</b> carry the child's DTO (or its identity) instead of the domain object; make the value
        /// serializable.</para>
        /// <para><b>Excuse:</b> on the domain object type.</para>
        /// </summary>
        public const string DtoShape = "Carma.DtoShape";

        /// <summary>
        /// <para><b>Checks</b> (on samples): no data is lost between a domain object and its DTO. A sample of the domain
        /// object (stored, with one live and one deleted child in each child list) has every stored field (every
        /// instance field outside the framework not marked [NotStored]) filled with a distinct value; it goes through
        /// <c>ToDto</c>, the data portal's JSON serialization and back, and <c>ToEntity</c>; every stored field must come
        /// back equal. Then a sample DTO goes through <c>ToEntity</c> and <c>ToDto</c>, and every property must come
        /// back equal (a DTO property the domain object does not read, or <c>ToDto</c> does not write).</para>
        /// <para><b>Runs:</b> unit tests; an error for data lost; a warning for a type it cannot test (no sample of the
        /// type or of a field's type, or the round trip throws).</para>
        /// <para><b>Fix:</b> map the field in the DTO, its constructor taking the domain object and the domain
        /// object's constructor taking the DTO; mark a cache or transient field [NotStored]; give a sample factory for a
        /// type it cannot create (<see cref="ConventionOptions.Samples"/>).</para>
        /// <para><b>Excuse:</b> on the domain object type.</para>
        /// </summary>
        public const string DtoRoundTrip = "Carma.DtoRoundTrip";

        /// <summary>
        /// <para><b>Checks</b> (on samples): a lookup or a query result is built correctly by its serialization
        /// constructor, and comes back from a JSON string as it was sent. A sample is built by the type's private
        /// [SerializationConstructor], each argument a distinct value (a lookup, a query result or a DTO among them built
        /// the same way). First, each property of a parameter's name and type must hold the value the parameter was
        /// given: one the constructor does not assign, or assigns another parameter to, is reported (two bool
        /// parameters swapped can go unnoticed: a bool has two values only). Then the sample is written as the server
        /// writes a data portal response and read back as the client reads one; written again, it must give the same
        /// string, and a property that differs is reported.</para>
        /// <para>Checks every concrete lookup and query result outside the framework that has its own private
        /// serialization constructor; a repository's derived class has none and is not checked (it adds no public
        /// members, see <see cref="ReadOnlyShape"/>, so it writes the same JSON as its base).</para>
        /// <para><b>Runs:</b> unit tests; an error for a property not set to its parameter, a value that changes or a round
        /// trip that throws; a warning for a type it cannot test (no sample of a parameter's type, or the constructor
        /// throws with the samples).</para>
        /// <para><b>Fix:</b> assign each serialization constructor parameter to the property of its name; give a sample
        /// factory for a type it cannot create (<see cref="ConventionOptions.Samples"/>), which then builds the whole
        /// sample (and the constructor is not checked, its arguments being unknown); excuse a type whose constructor
        /// changes a value on purpose (e.g. rounds it).</para>
        /// <para><b>Excuse:</b> on the type.</para>
        /// </summary>
        public const string ReadOnlyRoundTrip = "Carma.ReadOnlyRoundTrip";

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
        /// Gets the names of the security rules: <see cref="Authorization"/>, <see cref="LocalUseCase"/>,
        /// <see cref="SingletonDependencies"/> and <see cref="NoStaticDomainState"/>. They cannot be disabled, and a
        /// plugin cannot suppress them.
        /// </summary>
        public static IReadOnlyCollection<string> SecurityRules { get; } = new HashSet<string>(
            new[] { Authorization, LocalUseCase, SingletonDependencies, NoStaticDomainState },
            StringComparer.OrdinalIgnoreCase);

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
