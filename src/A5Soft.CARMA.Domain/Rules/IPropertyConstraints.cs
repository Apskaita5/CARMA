using System.Collections.Generic;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Metadata;

namespace A5Soft.CARMA.Domain.Rules
{
    /// <summary>
    /// The constraints of a property a GUI can act on before input, as declared by its validation rules:
    /// required, length and value limits, file limits and the allowed values of a choice list (lookups and enums,
    /// incl. flags).
    /// </summary>
    /// <remarks>
    /// <para>Got by <see cref="IValidationEngine.GetPropertyConstraints(string)"/> (unconditional rules only, no
    /// instance; allowed values rules need an instance, so every candidate is allowed) or
    /// <see cref="IValidationEngine.GetPropertyConstraints(object, string)"/> (rules enabled for the instance, bound
    /// to it). Only rules of <see cref="RuleSeverity.Error"/> severity make limits; every other rule is
    /// only reported after input as a broken rule.</para>
    /// <para>An instance bound object is a snapshot of the enabled state of the rules: get a new one when a property
    /// in <see cref="AllowedValuesDependOn"/> changes.</para>
    /// <para>Allowed values: a candidate failing an Error rule is hidden (<see cref="IsCandidateAllowed"/>); a candidate
    /// failing a Warning or Information rule is shown, marked with the issue (<see cref="GetCandidateIssues"/>, called
    /// lazily for the candidates rendered). The current value is never filtered out, even if not allowed or no longer
    /// among the candidates (<see cref="FilterCandidates{T}"/>, <see cref="GetEnumCandidates"/>).</para>
    /// </remarks>
    public interface IPropertyConstraints
    {
        /// <summary>Gets the name of the property constrained.</summary>
        string PropertyName { get; }

        /// <summary>Gets whether a value is required.</summary>
        bool IsRequired { get; }

        /// <summary>Gets the min length of a string value; null for none.</summary>
        int? MinLength { get; }

        /// <summary>Gets the max length of a string value; null for none.</summary>
        int? MaxLength { get; }

        /// <summary>Gets the min numeric value; null for none.</summary>
        double? MinValue { get; }

        /// <summary>Gets the max numeric value; null for none.</summary>
        double? MaxValue { get; }

        /// <summary>Gets the allowed file types; empty for any.</summary>
        IReadOnlyList<FileType> AllowedFileTypes { get; }

        /// <summary>Gets the max file size in MB; null for none.</summary>
        int? MaxFileSizeMB { get; }

        /// <summary>Gets whether allowed values rules apply to the property (choice lists need filtering by the
        /// constraints of an instance).</summary>
        bool HasAllowedValues { get; }

        /// <summary>Gets the properties whose change changes the allowed values (incl. the enabled state of the
        /// rules): refresh the choice list (and get new constraints) when one of them changes.</summary>
        IReadOnlyCollection<string> AllowedValuesDependOn { get; }

        /// <summary>
        /// Gets whether a candidate passes every allowed values rule of Error severity (stops at the first failure;
        /// no message is built). Null is always allowed.
        /// </summary>
        /// <param name="candidate">a lookup, an enum value or (for flags) a single bit value</param>
        bool IsCandidateAllowed(object candidate);

        /// <summary>
        /// Gets the issues of Warning and Information severity a candidate would cause (for a candidate shown);
        /// empty if none.
        /// </summary>
        /// <param name="candidate">a lookup, an enum value or (for flags) a single bit value</param>
        IReadOnlyList<BrokenRule> GetCandidateIssues(object candidate);

        /// <summary>
        /// Filters lookup candidates: the candidates allowed by Error rules, plus the current value even if it is not
        /// allowed or not among the candidates (matched by <c>Equals</c>, i.e. by id for lookups).
        /// </summary>
        /// <param name="candidates">the candidates, e.g. a lookup cache</param>
        /// <param name="currentValue">the current property value; null for none</param>
        /// <exception cref="System.InvalidOperationException">the property is an enum (use
        /// <see cref="GetEnumCandidates"/>)</exception>
        IReadOnlyList<T> FilterCandidates<T>(IEnumerable<T> candidates, object currentValue);

        /// <summary>
        /// Gets the candidates of an enum property: the values allowed by Error rules and not obsolete, plus every
        /// value of the current value. For a flags enum, single bit values only (no zero, no composite), each bit
        /// set in the current value always included. Aliases appear once.
        /// </summary>
        /// <param name="currentValue">the current property value; null for none</param>
        /// <exception cref="System.InvalidOperationException">the property is not an enum</exception>
        IReadOnlyList<IEnumValueMetadata> GetEnumCandidates(object currentValue);
    }
}
