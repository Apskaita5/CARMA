namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// An interface for a not both set (this and another property) rule rule.
    /// </summary>
    [Service(ServiceLifetime.Singleton)]
    public interface INotBothSetRule : IValidationRule
    {
    }
}
