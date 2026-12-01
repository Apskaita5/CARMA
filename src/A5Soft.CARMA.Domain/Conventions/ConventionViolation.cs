using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// A breach of a convention, found by a convention rule (<see cref="IConventionRule"/>): in unit tests, at startup
    /// (plugins) or when metadata is built.
    /// </summary>
    public sealed class ConventionViolation
    {
        private const int MaxListed = 25;


        /// <summary>
        /// Creates a new violation (an error, of no named rule).
        /// </summary>
        /// <param name="subject">the offending type (use case, service, lookup, domain object, query result etc.)</param>
        /// <param name="path">where in its signature or type graph, e.g. <c>parameter 0 (Order).Inner.Deep</c>;
        /// empty for the subject itself</param>
        /// <param name="message">what is wrong</param>
        public ConventionViolation(Type subject, string path, string message)
            : this(subject, path, message, null, ConventionSeverity.Error) { }

        /// <summary>
        /// Creates a new violation of a rule.
        /// </summary>
        /// <param name="subject">the offending type (use case, service, lookup, domain object, query result etc.)</param>
        /// <param name="path">where in its signature or type graph, e.g. <c>parameter 0 (Order).Inner.Deep</c>;
        /// empty for the subject itself</param>
        /// <param name="message">what is wrong</param>
        /// <param name="rule">the name of the rule breached (<see cref="IConventionRule.Name"/>); null for none</param>
        /// <param name="severity">how serious the breach is</param>
        public ConventionViolation(Type subject, string path, string message, string rule, ConventionSeverity severity)
            : this(subject, null, path, message, rule, severity) { }

        /// <summary>
        /// Creates a new violation of a member of the subject, or of a member reached from it (e.g. a property of a DTO
        /// a use case takes), so that the violation can be suppressed on the member
        /// (<see cref="SuppressConventionAttribute"/>).
        /// </summary>
        /// <param name="subject">the offending type (use case, service, lookup, domain object, query result etc.)</param>
        /// <param name="member">the offending member (a property, a method, a constructor, a field); null for the
        /// subject itself</param>
        /// <param name="path">where in its signature or type graph, e.g. <c>parameter 0 (Order).Inner.Deep</c>;
        /// empty for the subject itself</param>
        /// <param name="message">what is wrong</param>
        /// <param name="rule">the name of the rule breached (<see cref="IConventionRule.Name"/>); null for none</param>
        /// <param name="severity">how serious the breach is</param>
        public ConventionViolation(Type subject, MemberInfo member, string path, string message, string rule = null,
            ConventionSeverity severity = ConventionSeverity.Error)
        {
            Subject = subject ?? throw new ArgumentNullException(nameof(subject));
            Member = member;
            Path = path ?? string.Empty;
            Message = message ?? throw new ArgumentNullException(nameof(message));
            Rule = string.IsNullOrWhiteSpace(rule) ? null : rule.Trim();
            Severity = severity;
        }


        /// <summary>Gets the offending type (use case, service, lookup, domain object, query result etc.).</summary>
        public Type Subject { get; }

        /// <summary>
        /// Gets the offending member: of the subject, or reached from it (e.g. a property of a DTO a use case takes);
        /// null for the subject itself, or where no member is known.
        /// </summary>
        public MemberInfo Member { get; }

        /// <summary>Gets where in the subject's signature or type graph; empty for the subject itself.</summary>
        public string Path { get; }

        /// <summary>Gets what is wrong.</summary>
        public string Message { get; }

        /// <summary>
        /// Gets the name of the rule breached (<see cref="IConventionRule.Name"/>, e.g. <c>Carma.Authorization</c>);
        /// null for a violation found outside the rules (e.g. by a catalog at startup).
        /// </summary>
        public string Rule { get; }

        /// <summary>Gets how serious the breach is: an error fails a test and refuses a plugin, a warning does not.</summary>
        public ConventionSeverity Severity { get; }


        /// <summary>
        /// Gets the same violation as a breach of a rule, with the rule's severity.
        /// </summary>
        /// <param name="rule">the rule's name</param>
        /// <param name="severity">the rule's severity</param>
        public ConventionViolation Of(string rule, ConventionSeverity severity)
            => new ConventionViolation(Subject, Member, Path, Message, rule, severity);


        /// <inheritdoc />
        public override string ToString()
        {
            var text = string.IsNullOrEmpty(Path) ? $"{Subject}: {Message}" : $"{Subject}: {Path}: {Message}";
            var tag = Severity == ConventionSeverity.Warning ? "warning" : null;
            if (null != Rule) tag = null == tag ? Rule : $"{tag}, {Rule}";
            return null == tag ? text : $"{text} [{tag}]";
        }


        /// <summary>
        /// Formats a list of violations for an exception message or a log: a heading, then one violation per line,
        /// the first 25 only.
        /// </summary>
        /// <param name="heading">what was checked, e.g. "Plugin X is refused"</param>
        /// <param name="violations">the violations</param>
        public static string Format(string heading, IReadOnlyList<ConventionViolation> violations)
        {
            if (null == violations) throw new ArgumentNullException(nameof(violations));

            var listed = string.Join(Environment.NewLine, violations.Take(MaxListed).Select(v => "  " + v));
            var more = violations.Count > MaxListed
                ? $"{Environment.NewLine}  … and {violations.Count - MaxListed} more"
                : string.Empty;

            return $"{heading}: {violations.Count} convention violation(s):{Environment.NewLine}{listed}{more}";
        }
    }
}
