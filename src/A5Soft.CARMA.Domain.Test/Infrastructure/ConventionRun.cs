using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    /// <summary>
    /// Runs Domain convention rules over chosen types (never the whole test assembly, whose fixtures break the
    /// conventions on purpose).
    /// </summary>
    public static class ConventionRun
    {
        public static ConventionReport Run(string rule, params Type[] types) => Run(rule, null, types);

        public static ConventionReport Run(string rule, ConventionOptions options, params Type[] types)
            => DomainConventions.Run(rule, ConventionContext.For(types, options),
                DomainConventions.Rules.Where(r => r.Name == rule));

        /// <summary>
        /// The violations as "Subject.Path: message [rule, severity]", for exact assertions.
        /// </summary>
        public static IReadOnlyList<string> Describe(IEnumerable<ConventionViolation> violations)
            => violations.Select(v => $"{v.Subject.Name}.{v.Path}: {v.Message} [{v.Rule}, {v.Severity}]").ToList();

        public static string Messages(IEnumerable<ConventionViolation> violations)
            => string.Join(Environment.NewLine, violations.Select(v => v.Message));
    }

    /// <summary>
    /// A context checking the given types as a plugin's (every assembly counts as a plugin's).
    /// </summary>
    public sealed class PluginContext : ConventionContext
    {
        public PluginContext(IReadOnlyList<Type> types, ConventionOptions options = null)
            : base(Array.Empty<Assembly>(), types, types.Where(IsMetadataType).ToList(),
                types.Where(t => t.IsEnum).ToList(), options, ConventionScope.UnitTest) { }

        protected override bool IsPluginAssembly(Assembly assembly) => true;
    }
}
