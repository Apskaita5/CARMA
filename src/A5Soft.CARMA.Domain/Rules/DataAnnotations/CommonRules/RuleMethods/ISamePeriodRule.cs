namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// An interface for a same period (as another date property) rule.
    /// </summary>
    /// <remarks>Scoped: its implementation reads the (fiscal) year and week settings, e.g. of the tenant.</remarks>
    [Service(ServiceLifetime.Scoped)]
    public interface ISamePeriodRule : IValidationRule
    {
    }
}
