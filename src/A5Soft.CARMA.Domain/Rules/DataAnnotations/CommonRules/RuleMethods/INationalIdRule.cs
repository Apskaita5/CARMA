namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// An interface for a national (personal or company) identification number validation rule.
    /// </summary>
    [Service(ServiceLifetime.Singleton)]
    public interface INationalIdRule : IValidationRule
    {
    }
}
