namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// An interface for a VAT (value added tax) identification number validation rule.
    /// </summary>
    [Service(ServiceLifetime.Singleton)]
    public interface IVatIdRule : IValidationRule
    {
    }
}
