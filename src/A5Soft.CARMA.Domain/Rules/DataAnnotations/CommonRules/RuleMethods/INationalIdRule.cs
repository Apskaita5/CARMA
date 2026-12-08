namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// An interface for a national (personal or company) identification number validation rule.
    /// </summary>
    /// <remarks>Scoped: its implementation may read tenant settings (e.g. the tenant's home country).</remarks>
    [Service(ServiceLifetime.Scoped)]
    public interface INationalIdRule : IValidationRule
    {
    }
}
