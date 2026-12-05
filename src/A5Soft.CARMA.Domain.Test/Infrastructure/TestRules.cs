using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    // the rule implementations an app supplies, with fixed messages the tests assert

    public sealed class TestRequiredRule : RequiredRuleBase
    {
        protected override string GetLocalizedErrorMessageFor(string localizedPropName)
            => $"{localizedPropName} required";
    }

    public sealed class TestMinValueRule : MinValueRuleBase
    {
        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string minValue)
            => $"{localizedPropName} min {minValue}";
    }

    public sealed class TestMaxValueRule : MaxValueRuleBase
    {
        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string maxValue)
            => $"{localizedPropName} max {maxValue}";
    }

    public sealed class TestGreaterThanRule : GreaterThanRuleBase
    {
        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string localizedOtherPropName)
            => $"{localizedPropName} > {localizedOtherPropName}";
    }
}
