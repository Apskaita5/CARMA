namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// An interface for a same period (as another date property) rule.
    /// </summary>
    [Service(ServiceLifetime.Singleton)]
    public interface ISamePeriodRule : IValidationRule
    {
    }
}
