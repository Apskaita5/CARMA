using System;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// Suppresses the violations of a convention rule on the type or member it is put on, for a stated reason: the
    /// violations are reported as suppressed (<see cref="ConventionReport.Suppressed"/>), not as errors or warnings.
    /// </summary>
    /// <remarks>
    /// <para>On a type, it covers the violations of the type and of the members it declares; not those of its nested
    /// types (e.g. a nested DTO) nor of its derived types, which state their own. On a member (a property, a method, a
    /// constructor, a field), it covers the violations of that member only.</para>
    /// <para>The security rules (<see cref="CarmaRules.SecurityRules"/>) can only be suppressed in the app's own code: in
    /// a plugin (an assembly marked with the plugin's id) the suppression is ignored, and is an error in the plugin's
    /// unit tests.</para>
    /// <para>A suppression that suppresses nothing, names no known rule, or states no justification is a warning in unit
    /// tests (<see cref="CarmaRules.UnusedSuppression"/>), so that it does not outlive the code it excused. A
    /// suppression without a justification suppresses nothing.</para>
    /// <para>For a type that cannot carry the attribute (e.g. generated code), suppress in the options of the run
    /// (<see cref="ConventionOptions.Suppress"/>).</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct |
        AttributeTargets.Enum | AttributeTargets.Property | AttributeTargets.Method | AttributeTargets.Constructor |
        AttributeTargets.Field, AllowMultiple = true, Inherited = false)]
    public sealed class SuppressConventionAttribute : Attribute
    {
        /// <summary>
        /// Suppresses the violations of a rule on the type or member.
        /// </summary>
        /// <param name="rule">the rule's name (<see cref="IConventionRule.Name"/>, e.g.
        /// <see cref="CarmaRules.EntityToString"/>)</param>
        /// <param name="justification">why the rule does not apply here</param>
        public SuppressConventionAttribute(string rule, string justification)
        {
            Rule = rule?.Trim() ?? string.Empty;
            Justification = justification?.Trim() ?? string.Empty;
        }


        /// <summary>Gets the name of the rule suppressed.</summary>
        public string Rule { get; }

        /// <summary>Gets why the rule does not apply here.</summary>
        public string Justification { get; }
    }
}
