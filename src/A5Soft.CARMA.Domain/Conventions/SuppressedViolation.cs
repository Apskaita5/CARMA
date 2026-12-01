using System;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// A violation suppressed (<see cref="SuppressConventionAttribute"/>, <see cref="ConventionOptions.Suppress"/>), with
    /// the reason: listed by a report (<see cref="ConventionReport.Suppressed"/>), so that every exception can be
    /// reviewed in one place.
    /// </summary>
    public sealed class SuppressedViolation
    {
        /// <summary>
        /// Creates a suppressed violation.
        /// </summary>
        /// <param name="violation">the violation</param>
        /// <param name="justification">why it is suppressed</param>
        /// <param name="target">the type or member the suppression is declared on</param>
        public SuppressedViolation(ConventionViolation violation, string justification, string target)
        {
            Violation = violation ?? throw new ArgumentNullException(nameof(violation));
            Justification = justification ?? string.Empty;
            Target = target ?? string.Empty;
        }


        /// <summary>Gets the violation suppressed.</summary>
        public ConventionViolation Violation { get; }

        /// <summary>Gets why it is suppressed.</summary>
        public string Justification { get; }

        /// <summary>
        /// Gets the type or member the suppression is declared on (by an attribute), or the type suppressed by the
        /// options of the run.
        /// </summary>
        public string Target { get; }


        /// <inheritdoc />
        public override string ToString() => $"{Violation} (suppressed on {Target}: {Justification})";
    }
}
