namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// An interface for an IBAN (international bank account number) validation rule.
    /// </summary>
    [Service(ServiceLifetime.Singleton)]
    public interface IIbanRule : IValidationRule
    {
    }
}
