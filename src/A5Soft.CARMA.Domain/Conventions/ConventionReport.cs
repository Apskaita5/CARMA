using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// The violations of a convention run, errors and warnings, by rule; and the violations suppressed
    /// (<see cref="Suppressed"/>), which are neither.
    /// </summary>
    public sealed class ConventionReport : IReadOnlyList<ConventionViolation>
    {
        private readonly IReadOnlyList<ConventionViolation> _violations;


        /// <summary>
        /// Creates a report.
        /// </summary>
        /// <param name="subject">what was checked, e.g. "Assembly Acme.Domain", for the messages</param>
        /// <param name="violations">the violations found</param>
        /// <param name="suppressed">the violations suppressed; null for none</param>
        public ConventionReport(string subject, IEnumerable<ConventionViolation> violations,
            IEnumerable<SuppressedViolation> suppressed = null)
        {
            Subject = string.IsNullOrWhiteSpace(subject) ? "Conventions" : subject.Trim();
            _violations = (violations ?? Enumerable.Empty<ConventionViolation>()).Where(v => null != v).ToList();
            Suppressed = (suppressed ?? Enumerable.Empty<SuppressedViolation>()).Where(v => null != v).ToList();
        }


        /// <summary>Gets what was checked, e.g. "Assembly Acme.Domain".</summary>
        public string Subject { get; }

        /// <summary>Gets the errors.</summary>
        public IReadOnlyList<ConventionViolation> Errors
            => _violations.Where(v => v.Severity == ConventionSeverity.Error).ToList();

        /// <summary>Gets the warnings.</summary>
        public IReadOnlyList<ConventionViolation> Warnings
            => _violations.Where(v => v.Severity == ConventionSeverity.Warning).ToList();

        /// <summary>
        /// Gets the violations suppressed (<see cref="SuppressConventionAttribute"/>, <see cref="ConventionOptions.Suppress"/>),
        /// with their reasons: neither errors nor warnings, and not among the report's items.
        /// </summary>
        public IReadOnlyList<SuppressedViolation> Suppressed { get; }

        /// <summary>Gets a value indicating whether there is an error.</summary>
        public bool HasErrors => _violations.Any(v => v.Severity == ConventionSeverity.Error);

        /// <inheritdoc />
        public int Count => _violations.Count;

        /// <inheritdoc />
        public ConventionViolation this[int index] => _violations[index];


        /// <summary>
        /// Gets the violations of one rule, as a report of their own.
        /// </summary>
        /// <param name="rule">the rule's name (<see cref="IConventionRule.Name"/>), compared ignoring case</param>
        public ConventionReport For(string rule)
            => new ConventionReport($"{Subject}, rule {rule}",
                _violations.Where(v => string.Equals(v.Rule, rule, StringComparison.OrdinalIgnoreCase)),
                Suppressed.Where(v => string.Equals(v.Violation.Rule, rule, StringComparison.OrdinalIgnoreCase)));

        /// <summary>
        /// Formats the violations of a severity and above (all by default) for a message or a log.
        /// </summary>
        /// <param name="minimum">the least severity listed</param>
        public string Format(ConventionSeverity minimum = ConventionSeverity.Warning)
        {
            var listed = _violations.Where(v => v.Severity <= minimum).ToList();
            return listed.Count < 1 ? $"{Subject}: no convention violations" : ConventionViolation.Format(Subject, listed);
        }

        /// <summary>
        /// Throws if there is an error; warnings never throw.
        /// </summary>
        /// <exception cref="InvalidOperationException">there are errors; the message lists them</exception>
        public void ThrowIfErrors()
        {
            if (HasErrors) throw new InvalidOperationException(Format(ConventionSeverity.Error));
        }

        /// <inheritdoc />
        public IEnumerator<ConventionViolation> GetEnumerator() => _violations.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        public override string ToString() => Format();
    }
}
