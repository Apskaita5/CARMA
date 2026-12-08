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
