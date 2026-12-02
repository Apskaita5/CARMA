using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Metadata;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// What a convention rule checks (<see cref="IConventionRule.Check"/>): the types of one or more assemblies checked
    /// together, as found by one scan, the options of the run, and the violations found so far
    /// (<see cref="Report(IConventionRule, Type, MemberInfo, string, string)"/>).
    /// The application layer derives a richer context (use cases, services, wire types etc.).
    /// </summary>
    /// <remarks>
    /// <para>A context is created by the framework from a real scan (<see cref="For(Assembly, ConventionOptions)"/>,
    /// <see cref="For(IEnumerable{Assembly}, ConventionOptions)"/>, <see cref="For(IEnumerable{Type}, ConventionOptions)"/>,
    /// the latter for testing a rule over a few types), and read by one rule at a time.</para>
    /// <para>Every violation reported is matched against the suppressions (<see cref="SuppressConventionAttribute"/> on
    /// the subject, on the member or on the member's declaring type; <see cref="ConventionOptions.Suppress"/>), so a rule
    /// need not know about them: it reports the member where it has one
    /// (<see cref="Report(IConventionRule, Type, MemberInfo, string, string)"/>), so that the member can be excused alone.
    /// A suppression of a security rule (<see cref="CarmaRules.SecurityRules"/>) declared in a plugin assembly
    /// (<see cref="IsPlugin"/>) is ignored.</para>
    /// </remarks>
    public class ConventionContext
    {
        private readonly List<ConventionViolation> _violations = new List<ConventionViolation>();
        private readonly List<SuppressedViolation> _suppressed = new List<SuppressedViolation>();
        private readonly HashSet<string> _usedSuppressions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<ConventionOptions.TypeSuppression> _usedTypeSuppressions
            = new HashSet<ConventionOptions.TypeSuppression>();


        /// <summary>
        /// Creates a context over types already scanned.
        /// </summary>
        /// <param name="assemblies">the assemblies checked together; empty for a set of types (a rule's test)</param>
        /// <param name="types">every type checked</param>
        /// <param name="metadataTypes">the classes and interfaces with metadata
        /// (<see cref="DomainConventions.IsMetadataRelevant"/>)</param>
        /// <param name="enumTypes">the enums</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        /// <param name="scope">where the rules run: <see cref="ConventionScope.UnitTest"/> or
        /// <see cref="ConventionScope.Startup"/></param>
        protected internal ConventionContext(IReadOnlyList<Assembly> assemblies, IReadOnlyList<Type> types,
            IReadOnlyList<Type> metadataTypes, IReadOnlyList<Type> enumTypes, ConventionOptions options,
            ConventionScope scope)
        {
            if (scope != ConventionScope.UnitTest && scope != ConventionScope.Startup) throw new ArgumentException(
                "A context is checked either in unit tests or at startup.", nameof(scope));

            Assemblies = assemblies ?? throw new ArgumentNullException(nameof(assemblies));
            Types = types ?? throw new ArgumentNullException(nameof(types));
            MetadataTypes = metadataTypes ?? throw new ArgumentNullException(nameof(metadataTypes));
            EnumTypes = enumTypes ?? throw new ArgumentNullException(nameof(enumTypes));
            Options = options ?? new ConventionOptions();
            Scope = scope;
        }


        /// <summary>
        /// Gets the assemblies checked together (for a plugin, its library and parts); empty for a set of types (a
        /// rule's test). A rule over an assembly's own declarations (e.g. its resources) checks each in turn.
        /// </summary>
        public IReadOnlyList<Assembly> Assemblies { get; }

        /// <summary>Gets every type checked: the assemblies' (for a plugin, its library's and its parts').</summary>
        public IReadOnlyList<Type> Types { get; }

        /// <summary>
        /// Gets the classes and interfaces with metadata: domain objects, query results and types declaring metadata
        /// attributes (<see cref="DomainConventions.IsMetadataRelevant"/>).
        /// </summary>
        public IReadOnlyList<Type> MetadataTypes { get; }

        /// <summary>Gets the enums.</summary>
        public IReadOnlyList<Type> EnumTypes { get; }

        /// <summary>Gets the options of the run.</summary>
        public ConventionOptions Options { get; }

        /// <summary>Gets the metadata provider of the run (<see cref="ConventionOptions.Metadata"/>).</summary>
        public IMetadataProvider Metadata => Options.Metadata;

        /// <summary>Gets the cultures whose texts are checked (<see cref="ConventionOptions.Cultures"/>).</summary>
        public IReadOnlyList<CultureInfo> Cultures => Options.GetCultures();

        /// <summary>
        /// Gets where the rules run: <see cref="ConventionScope.UnitTest"/> or <see cref="ConventionScope.Startup"/>.
        /// </summary>
        public ConventionScope Scope { get; }

        /// <summary>
        /// Gets what is checked, for the messages: e.g. "Assembly Acme.Domain", "Assemblies Acme.Domain, Acme.Application"
        /// or "Types".
        /// </summary>
        public string Description => Assemblies.Count < 1 ? "Types"
            : $"{(Assemblies.Count == 1 ? "Assembly" : "Assemblies")} " +
                string.Join(", ", Assemblies.Select(a => a.GetName().Name));

        /// <summary>Gets the violations reported so far (not those suppressed).</summary>
        public IReadOnlyList<ConventionViolation> Violations => _violations;

        /// <summary>Gets the violations suppressed so far.</summary>
        public IReadOnlyList<SuppressedViolation> Suppressed => _suppressed;


        /// <summary>
        /// Reports a violation of a rule by a type itself, with the rule's name and severity.
        /// </summary>
        /// <param name="rule">the rule breached</param>
        /// <param name="subject">the offending type</param>
        /// <param name="path">where in the type (a member, a parameter, a path in its type graph); empty for the type
        /// itself</param>
        /// <param name="message">what is wrong</param>
        public void Report(IConventionRule rule, Type subject, string path, string message)
            => Report(rule, subject, null, path, message);

        /// <summary>
        /// Reports a violation of a rule by a member, with the rule's name and severity: the member can then be excused
        /// alone (<see cref="SuppressConventionAttribute"/>).
        /// </summary>
        /// <param name="rule">the rule breached</param>
        /// <param name="subject">the offending type</param>
        /// <param name="member">the offending member: of the subject, or reached from it (e.g. a property of a DTO a use
        /// case takes); null for the type itself</param>
        /// <param name="path">where in the type (a member, a parameter, a path in its type graph); empty for the type
        /// itself</param>
        /// <param name="message">what is wrong</param>
        public void Report(IConventionRule rule, Type subject, MemberInfo member, string path, string message)
        {
            if (null == rule) throw new ArgumentNullException(nameof(rule));
            Add(new ConventionViolation(subject, member, path, message, rule.Name, rule.Severity));
        }

        /// <summary>
        /// Reports a violation of a rule with a severity of its own, e.g. a rule whose findings are errors but for a
        /// suspicion, which is a warning.
        /// </summary>
        /// <param name="rule">the rule breached</param>
        /// <param name="subject">the offending type</param>
        /// <param name="member">the offending member; null for the type itself</param>
        /// <param name="path">where in the type; empty for the type itself</param>
        /// <param name="message">what is wrong</param>
        /// <param name="severity">how serious this violation is</param>
        public void Report(IConventionRule rule, Type subject, MemberInfo member, string path, string message,
            ConventionSeverity severity)
        {
            if (null == rule) throw new ArgumentNullException(nameof(rule));
            Add(new ConventionViolation(subject, member, path, message, rule.Name, severity));
        }

        /// <summary>
        /// Reports violations found by other means (e.g. a catalog's checks) as violations of a rule.
        /// </summary>
        /// <param name="rule">the rule breached</param>
        /// <param name="violations">the violations</param>
        public void Report(IConventionRule rule, IEnumerable<ConventionViolation> violations)
        {
            if (null == rule) throw new ArgumentNullException(nameof(rule));
            if (null == violations) throw new ArgumentNullException(nameof(violations));
            foreach (var violation in violations.Where(v => null != v)) Add(violation.Of(rule.Name, rule.Severity));
        }

        /// <summary>
        /// Gets whether an assembly is a plugin's (its library or a part), where the security rules cannot be
        /// suppressed, and whose resources are its own.
        /// </summary>
        /// <param name="assembly">the assembly</param>
        public bool IsPlugin(Assembly assembly) => null != assembly && IsPluginAssembly(assembly);

        /// <summary>
        /// Gets whether an assembly is a plugin's (<see cref="IsPlugin"/>). The domain layer knows no plugins: none.
        /// </summary>
        /// <param name="assembly">the assembly, not null</param>
        protected virtual bool IsPluginAssembly(Assembly assembly) => false;

        #region Suppressions

        private void Add(ConventionViolation violation)
        {
            if (null == violation.Rule || !TrySuppress(violation)) _violations.Add(violation);
        }

        private bool TrySuppress(ConventionViolation violation)
        {
            var rule = violation.Rule;
            var security = CarmaRules.IsSecurity(rule);

            // by attribute: on the member, on the member's declaring type, on the subject
            var targets = new List<MemberInfo>();
            if (null != violation.Member)
            {
                targets.Add(violation.Member);
                if (null != violation.Member.DeclaringType) targets.Add(violation.Member.DeclaringType);
            }
            targets.Add(violation.Subject);

            foreach (var target in targets.Distinct())
            {
                foreach (var suppression in GetSuppressions(target).Where(s =>
                    string.Equals(s.Rule, rule, StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(s.Justification)))
                {
                    _usedSuppressions.Add(GetKey(target, rule));
                    if (security && IsPlugin(GetAssembly(target))) continue;  // reported by CheckSuppressions

                    _suppressed.Add(new SuppressedViolation(violation, suppression.Justification, Describe(target)));
                    return true;
                }
            }

            // by the options: on the subject or the member's declaring type
            foreach (var suppression in Options.Suppressions.Where(s =>
                string.Equals(s.Rule, rule, StringComparison.OrdinalIgnoreCase)
                && (s.Type == violation.Subject || s.Type == violation.Member?.DeclaringType)))
            {
                _usedTypeSuppressions.Add(suppression);
                if (security && IsPlugin(suppression.Type.Assembly)) continue;

                _suppressed.Add(new SuppressedViolation(violation, suppression.Justification,
                    $"{suppression.Type} (options)"));
                return true;
            }

            return false;
        }

        /// <summary>
        /// Checks the suppressions of the types checked, after the rules ran (unit tests only): a suppression of a
        /// security rule in a plugin is an error; one that names no known rule, states no justification, or (for a rule
        /// run) suppresses nothing is a warning (<see cref="CarmaRules.UnusedSuppression"/>), unless that is disabled.
        /// </summary>
        /// <param name="ran">the names of the rules run</param>
        /// <param name="declared">the names of the rules known to the run but not run (e.g. those declared for
        /// another scope, or disabled)</param>
        internal void CheckSuppressions(IReadOnlyCollection<string> ran, IEnumerable<string> declared)
        {
            if (Scope != ConventionScope.UnitTest) return;

            var warn = !Options.Disabled.Contains(CarmaRules.UnusedSuppression);
            var known = new HashSet<string>(CarmaRules.All.Concat(Options.Rules.Where(r => null != r).Select(r => r.Name))
                .Concat(Options.Disabled).Concat(declared ?? Enumerable.Empty<string>()).Concat(ran),
                StringComparer.OrdinalIgnoreCase);
            var ranSet = new HashSet<string>(ran, StringComparer.OrdinalIgnoreCase);

            void Warn(MemberInfo target, string message)
            {
                if (warn) _violations.Add(new ConventionViolation(GetSubject(target), target is Type ? null : target,
                    target is Type ? string.Empty : target.Name, message, CarmaRules.UnusedSuppression,
                    ConventionSeverity.Warning));
            }

            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                | BindingFlags.Static | BindingFlags.DeclaredOnly;

            foreach (var type in Types.Distinct())
            {
                MemberInfo[] members;
                try
                {
                    members = type.GetMembers(all).Where(m => m.MemberType != MemberTypes.NestedType).ToArray();
                }
                catch (Exception)
                {
                    continue;
                }

                foreach (var target in new MemberInfo[] { type }.Concat(members))
                {
                    foreach (var suppression in GetSuppressions(target))
                    {
                        if (string.IsNullOrEmpty(suppression.Rule) || !known.Contains(suppression.Rule))
                            Warn(target, $"suppresses rule '{suppression.Rule}', which is not a known rule");
                        else if (CarmaRules.IsSecurity(suppression.Rule) && IsPlugin(GetAssembly(target)))
                            _violations.Add(new ConventionViolation(GetSubject(target), target is Type ? null : target,
                                target is Type ? string.Empty : target.Name, $"suppresses security rule " +
                                $"{suppression.Rule}, which a plugin cannot: the suppression is ignored",
                                CarmaRules.SecurityRules.First(n => string.Equals(n, suppression.Rule,
                                    StringComparison.OrdinalIgnoreCase)), ConventionSeverity.Error));
                        else if (string.IsNullOrWhiteSpace(suppression.Justification))
                            Warn(target, $"suppresses rule {suppression.Rule} without a justification, so it " +
                                "suppresses nothing");
                        else if (ranSet.Contains(suppression.Rule)
                            && !_usedSuppressions.Contains(GetKey(target, suppression.Rule)))
                            Warn(target, $"suppresses rule {suppression.Rule}, which found nothing to suppress here: " +
                                "remove the suppression");
                    }
                }
            }

            var types = new HashSet<Type>(Types);
            foreach (var suppression in Options.Suppressions.Where(s => types.Contains(s.Type)))
            {
                if (!known.Contains(suppression.Rule))
                    Warn(suppression.Type, $"is suppressed by the options for rule '{suppression.Rule}', which is not " +
                        "a known rule");
                else if (ranSet.Contains(suppression.Rule) && !_usedTypeSuppressions.Contains(suppression))
                    Warn(suppression.Type, $"is suppressed by the options for rule {suppression.Rule}, which found " +
                        "nothing to suppress here: remove the suppression");
            }
        }

        private static IEnumerable<SuppressConventionAttribute> GetSuppressions(MemberInfo target)
        {
            try
            {
                return target.GetCustomAttributes<SuppressConventionAttribute>(false).ToList();
            }
            catch (Exception)   // e.g. an attribute type that cannot be loaded
            {
                return Enumerable.Empty<SuppressConventionAttribute>();
            }
        }

        // members are compared by module and metadata token: the same member reflected through different types
        // (e.g. a base property through a derived type) is a different MemberInfo instance
        private static string GetKey(MemberInfo target, string rule)
            => $"{target.Module.ModuleVersionId}:{target.MetadataToken}:{rule}";

        private static Assembly GetAssembly(MemberInfo target)
            => (target as Type ?? target.DeclaringType)?.Assembly ?? target.Module.Assembly;

        private static Type GetSubject(MemberInfo target) => target as Type ?? target.DeclaringType;

        private static string Describe(MemberInfo target)
            => target is Type type ? type.ToString() : $"{target.DeclaringType}.{target.Name}";

        #endregion

        #region Factories

        /// <summary>
        /// Creates a context over the types of an assembly, for the domain rules (<see cref="DomainConventions"/>).
        /// </summary>
        /// <param name="assembly">the assembly</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        /// <exception cref="InvalidOperationException">some types of the assembly cannot be loaded</exception>
        public static ConventionContext For(Assembly assembly, ConventionOptions options = null)
        {
            if (null == assembly) throw new ArgumentNullException(nameof(assembly));
            return For(new[] { assembly }, options);
        }

        /// <summary>
        /// Creates a context over the types of several assemblies checked together, for the domain rules
        /// (<see cref="DomainConventions"/>).
        /// </summary>
        /// <param name="assemblies">the assemblies (duplicates are checked once)</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        /// <exception cref="ArgumentException">no assembly is given</exception>
        /// <exception cref="InvalidOperationException">some types of an assembly cannot be loaded</exception>
        public static ConventionContext For(IEnumerable<Assembly> assemblies, ConventionOptions options = null)
        {
            var list = GetAssemblies(assemblies);
            return Create(list, list.SelectMany(GetTypes).ToList(), options);
        }

        /// <summary>
        /// Creates a context over a few types, e.g. for testing a rule.
        /// </summary>
        /// <param name="types">the types</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        public static ConventionContext For(IEnumerable<Type> types, ConventionOptions options = null)
        {
            if (null == types) throw new ArgumentNullException(nameof(types));
            return Create(Array.Empty<Assembly>(), types.Where(t => null != t).Distinct().ToList(), options);
        }

        /// <summary>
        /// Gets the assemblies of a run: those given, each once.
        /// </summary>
        /// <exception cref="ArgumentException">no assembly is given</exception>
        protected internal static IReadOnlyList<Assembly> GetAssemblies(IEnumerable<Assembly> assemblies)
        {
            if (null == assemblies) throw new ArgumentNullException(nameof(assemblies));

            var list = assemblies.Where(a => null != a).Distinct().ToList();
            if (list.Count < 1) throw new ArgumentException("No assembly to check.", nameof(assemblies));
            return list;
        }

        /// <summary>
        /// Gets the types of an assembly.
        /// </summary>
        /// <exception cref="InvalidOperationException">some types cannot be loaded; the message tells which</exception>
        protected internal static Type[] GetTypes(Assembly assembly)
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

        /// <summary>
        /// Gets whether a type is checked for its metadata declarations: a class or interface, not an open generic,
        /// relevant to metadata (<see cref="DomainConventions.IsMetadataRelevant"/>).
        /// </summary>
        protected internal static bool IsMetadataType(Type type)
            => (type.IsClass || type.IsInterface) && !type.ContainsGenericParameters
                && DomainConventions.IsMetadataRelevant(type);

        private static ConventionContext Create(IReadOnlyList<Assembly> assemblies, IReadOnlyList<Type> types,
            ConventionOptions options)
            => new ConventionContext(assemblies, types, types.Where(IsMetadataType).ToList(),
                types.Where(t => t.IsEnum).ToList(), options, ConventionScope.UnitTest);

        #endregion
    }
}
