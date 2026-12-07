namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// An interface for an item count (of a child list) rule.
    /// </summary>
    [Service(ServiceLifetime.Singleton)]
    public interface IItemCountRule : IValidationRule
    {
    }
}
