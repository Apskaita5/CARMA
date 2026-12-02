using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// The options of a convention run: the metadata provider and cultures of the text checks, extra rules, rules
    /// disabled, suppressions per type, the least severity reported, and the host of a plugin checked as the host's
    /// (<see cref="AsPlugin"/>).
    /// </summary>
    public sealed class ConventionOptions
    {
        private readonly List<TypeSuppression> _suppressions = new List<TypeSuppression>();
        private readonly List<Assembly> _host = new List<Assembly>();
        private IMetadataProvider _metadata;


        /// <summary>
        /// Gets or sets the app's metadata provider, for the metadata texts and the actions' confirmations; null (the
        /// default) for the framework's (<see cref="DefaultMetadataProvider"/>).
        /// </summary>
        public IMetadataProvider Metadata
        {
            get => _metadata ?? (_metadata = new DefaultMetadataProvider());
            set => _metadata = value;
        }

        /// <summary>
        /// Gets the cultures whose texts are checked, each under that culture; none (the default) for the current UI
        /// culture.
        /// </summary>
        public List<CultureInfo> Cultures { get; } = new List<CultureInfo>();

        /// <summary>
        /// Gets the rules run besides the built-in ones and those found in the assemblies checked
        /// (<see cref="ConventionRuleAttribute"/>), e.g. a rule of a test project (unique names).
        /// </summary>
        public List<IConventionRule> Rules { get; } = new List<IConventionRule>();

        /// <summary>
        /// Gets the sample factories of the types the rules working on instances cannot create themselves
        /// (<see cref="CarmaRules.DtoRoundTrip"/>), e.g. <c>options.Samples.For&lt;Money&gt;(() =&gt; new Money(12.34m,
        /// "EUR"))</c>.
        /// </summary>
        public ConventionSamples Samples { get; } = new ConventionSamples();

        /// <summary>
        /// Gets the names of the rules not run at all (<see cref="IConventionRule.Name"/>, e.g.
        /// <see cref="CarmaRules.MetadataTextFormat"/>), compared ignoring case: for a rule an app does not follow. An
        /// exception of a type or a member is suppressed where it is instead (<see cref="SuppressConventionAttribute"/>,
        /// <see cref="Suppress"/>). The security rules (<see cref="CarmaRules.SecurityRules"/>) cannot be disabled.
        /// </summary>
        public HashSet<string> Disabled { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets or sets the least severity reported: <see cref="ConventionSeverity.Warning"/> (the default) reports
        /// everything, <see cref="ConventionSeverity.Error"/> errors only.
        /// </summary>
        public ConventionSeverity MinimumSeverity { get; set; } = ConventionSeverity.Warning;


        /// <summary>
        /// Gets the assemblies of the host a plugin is checked as accepted by (<see cref="AsPlugin"/>); empty for none.
        /// </summary>
        public IReadOnlyList<Assembly> Host => _host;

        /// <summary>Gets the suppressions per type (<see cref="Suppress"/>).</summary>
        internal IReadOnlyList<TypeSuppression> Suppressions => _suppressions;


        /// <summary>
        /// Suppresses the violations of a rule on a type and the members it declares (not its nested or derived types),
        /// for a type that cannot carry <see cref="SuppressConventionAttribute"/>, e.g. generated code or a resource type
        /// (whose entries cannot carry attributes). A security rule (<see cref="CarmaRules.SecurityRules"/>) is
        /// suppressed this way for the app's own types only, never a plugin's.
        /// </summary>
        /// <param name="rule">the rule's name (<see cref="IConventionRule.Name"/>)</param>
        /// <param name="type">the type</param>
        /// <param name="justification">why the rule does not apply to the type</param>
        /// <returns>the options, for chaining</returns>
        /// <exception cref="ArgumentException">the rule's name or the justification is empty</exception>
        public ConventionOptions Suppress(string rule, Type type, string justification)
        {
            if (string.IsNullOrWhiteSpace(rule)) throw new ArgumentException("A rule's name is required.", nameof(rule));
            if (null == type) throw new ArgumentNullException(nameof(type));
            if (string.IsNullOrWhiteSpace(justification)) throw new ArgumentException(
                "A suppression states why the rule does not apply.", nameof(justification));

            _suppressions.Add(new TypeSuppression(rule.Trim(), type, justification.Trim()));
            return this;
        }

        /// <summary>
        /// Checks the plugin of the run (its library and parts) as the host would accept it at startup, in the plugin's
        /// unit tests: the host's startup rules (<see cref="ConventionRuleAttribute"/>, <see cref="ConventionScope.Startup"/>)
        /// run too, and the plugin is checked against the host's assemblies as at startup (its parts, wire names,
        /// overrides of services, its menu part, its forms, actions and user menu items: <see cref="CarmaRules.PluginAcceptance"/>);
        /// the main menu is checked over a container (<see cref="CarmaRules.MainMenuBuild"/>). The host's startup options (its IoC manager's
        /// <c>StartupConventions</c>) are not known here: a rule the host relaxes for plugins is still applied, so the
        /// check is never looser than startup.
        /// </summary>
        /// <param name="host">the host's assemblies (those its IoC manager scans); the framework's are added</param>
        /// <returns>the options, for chaining</returns>
        /// <exception cref="ArgumentException">no host assembly is given</exception>
        public ConventionOptions AsPlugin(params Assembly[] host)
        {
            var assemblies = (host ?? Array.Empty<Assembly>()).Where(a => null != a).ToList();
            if (assemblies.Count < 1) throw new ArgumentException("A host assembly is required.", nameof(host));

            foreach (var assembly in assemblies.Where(a => !_host.Contains(a))) _host.Add(assembly);
            return this;
        }

        /// <summary>Gets the cultures checked: those given, or the current UI culture.</summary>
        public IReadOnlyList<CultureInfo> GetCultures()
            => Cultures.Where(c => null != c).Distinct().DefaultIfEmpty(CultureInfo.CurrentUICulture).ToList();

        /// <summary>
        /// Gets the rules of a run for a scope: the built-in ones and <see cref="Rules"/>, those of the scope, not
        /// disabled.
        /// </summary>
        /// <param name="builtIn">the built-in rules</param>
        /// <param name="scope">the scope of the run</param>
        /// <exception cref="InvalidOperationException">two rules have the same name; or a security rule is
        /// disabled</exception>
        public IReadOnlyList<IConventionRule> Select(IEnumerable<IConventionRule> builtIn, ConventionScope scope)
            => Select(builtIn, scope, null);

        /// <summary>
        /// Gets the rules of a run for a scope: the built-in ones, <see cref="Rules"/> and the rules found
        /// (<see cref="ConventionRuleAttribute"/>), those of the scope, not disabled. A rule both listed and found runs
        /// once.
        /// </summary>
        /// <param name="builtIn">the built-in rules</param>
        /// <param name="scope">the scope of the run</param>
        /// <param name="found">the rules found in the assemblies (<see cref="DomainConventions.FindRules"/>); null for
        /// none</param>
        /// <exception cref="InvalidOperationException">two rules have the same name; or a security rule is
        /// disabled</exception>
        public IReadOnlyList<IConventionRule> Select(IEnumerable<IConventionRule> builtIn, ConventionScope scope,
            IEnumerable<IConventionRule> found)
        {
            var security = Disabled.FirstOrDefault(CarmaRules.IsSecurity);
            if (null != security) throw new InvalidOperationException($"Convention rule {security} is a security rule, " +
                "which cannot be disabled: suppress it where it does not apply (SuppressConventionAttribute).");

            var listed = Rules.Where(r => null != r).ToList();
            var all = (builtIn ?? Enumerable.Empty<IConventionRule>()).Where(r => null != r)
                .Concat(listed)
                .Concat((found ?? Enumerable.Empty<IConventionRule>())
                    .Where(r => null != r && listed.All(l => l.GetType() != r.GetType()))
                    .GroupBy(r => r.GetType()).Select(g => g.First()))
                .ToList();

            var duplicate = all.GroupBy(r => r.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
            if (null != duplicate) throw new InvalidOperationException(
                $"Convention rules {string.Join(" and ", duplicate.Select(r => r.GetType().FullName))} have the same " +
                $"name {duplicate.Key}.");

            return all.Where(r => (r.Scope & scope) != 0 && !Disabled.Contains(r.Name)).ToList();
        }


        /// <summary>A suppression of a rule on a type, by the options of a run.</summary>
        internal sealed class TypeSuppression
        {
            internal TypeSuppression(string rule, Type type, string justification)
            {
                Rule = rule;
                Type = type;
                Justification = justification;
            }

            internal string Rule { get; }
            internal Type Type { get; }
            internal string Justification { get; }
        }
    }
}
