namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// An interface for a VAT (value added tax) identification number validation rule.
    /// </summary>
    /// <remarks>Scoped: its implementation may read tenant settings (e.g. the tenant's home country).</remarks>
    [Service(ServiceLifetime.Scoped)]
    public interface IVatIdRule : IValidationRule
    {
    }
}
