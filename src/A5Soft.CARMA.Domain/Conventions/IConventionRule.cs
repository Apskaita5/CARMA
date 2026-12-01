namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// A convention rule: one check over the types of one or more assemblies (<see cref="ConventionContext"/>),
    /// reporting its violations (<see cref="ConventionContext.Report(IConventionRule, System.Type,
    /// System.Reflection.MemberInfo, string, string)"/>), which may be suppressed where they do not apply
    /// (<see cref="SuppressConventionAttribute"/>).
    /// </summary>
    /// <remarks>
    /// A rule is stateless and deterministic, and only reads the context; the same instance may check several contexts,
    /// at startup in parallel. Its name is a stable key: violations carry it, and options disable a rule by it.
    /// </remarks>
    public interface IConventionRule
    {
        /// <summary>
        /// Gets the rule's name: a stable key, unique among the rules, prefixed by its owner, e.g.
        /// <c>Carma.Authorization</c> (<see cref="CarmaRules"/>) or <c>Acme.AuditableEntities</c>.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets where the rule runs: in unit tests, at startup over every plugin, or both (see the remarks of
        /// <see cref="ConventionScope"/> for what a startup rule may do).
        /// </summary>
        ConventionScope Scope { get; }

        /// <summary>Gets the severity of the rule's violations.</summary>
        ConventionSeverity Severity { get; }

        /// <summary>
        /// Checks the types of the context, reporting each violation, with the offending member where there is one
        /// (<see cref="ConventionContext.Report(IConventionRule, System.Type, System.Reflection.MemberInfo, string,
        /// string)"/>).
        /// </summary>
        /// <param name="context">what is checked</param>
        void Check(ConventionContext context);
    }
}
