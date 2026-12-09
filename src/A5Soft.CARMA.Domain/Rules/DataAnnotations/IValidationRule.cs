namespace A5Soft.CARMA.Domain.Rules.DataAnnotations
{
    /// <summary>
    /// Base interface for all validation rules that can be resolved via DI.
    /// </summary>
    /// <remarks>
    /// <para>The lifetime of a rule is its rule interface's (<see cref="ServiceAttribute"/>). The framework's common
    /// rules are singletons, except the ones whose app implementation reads tenant settings, which are scoped
    /// (<c>INationalIdRule</c>, <c>IVatIdRule</c>, <c>ISamePeriodRule</c>). A singleton rule takes singleton services
    /// only (e.g. <see cref="IClock"/>); a scoped one may take scoped services too (e.g. the tenant's settings).</para>
    /// <para>An app's own rule interface may be scoped, or <see cref="TenantScopedAttribute"/> (and scoped) so that a
    /// tenant plugin can replace its implementation. A validation engine resolves all the rules of an entity type when
    /// it is first built in a scope: every scope that creates an entity with a tenant scoped rule needs a tenant.
    /// </para>
    /// <para>Whatever the lifetime, an implementation is stateless (no fields that change after construction) and
    /// thread safe.</para>
    /// <para>A rule does no I/O: it takes no repository, use case or other service that reads a database or calls a
    /// server. Rules run synchronously on every property change: one that reads a database blocks the GUI, and on a
    /// server runs once per property per request. What a rule needs comes from the object (e.g. a lookup property),
    /// or from a service holding data loaded beforehand (e.g. a scoped settings service); a check that needs the
    /// database (e.g. a unique code) belongs to the use case or the repository.</para>
    /// <para>The framework's common rules (<c>CommonRules.RuleMethods</c>) are abstract: the app derives each
    /// one it uses and supplies the localized messages, for the current UI culture at the time of the call. A message
    /// is never blank: a broken common rule with a blank message throws, naming the rule and the culture.</para>
    /// </remarks>
    public interface IValidationRule
    {
        /// <summary>
        /// Returns a broken rule if the business rule is violated.
        /// </summary>
        BrokenRule GetValidationResult(IValidationContext context);
    }
}
