namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// An interface for a phone number validation rule.
    /// </summary>
    [Service(ServiceLifetime.Singleton)]
    public interface IPhoneNumberRule : IValidationRule
    {
    }
}
