using System;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    /// <summary>
    /// A domain context for tests: the default metadata and validation providers, with the test rule
    /// implementations (fixed English messages, no resources).
    /// </summary>
    public sealed class DomainTestContext : IDomainContext
    {
        public DomainTestContext(BindingMode bindingMode = BindingMode.WinForms, IClock clock = null)
        {
            Clock = clock ?? new TestClock();
            MetadataProvider = new DefaultMetadataProvider();
            ValidationProvider = new DefaultValidationEngineProvider(MetadataProvider,
                new ServiceProviderRuleProvider(new RuleServices()));
            BindingMode = bindingMode;
        }

        public IMetadataProvider MetadataProvider { get; }

        public IValidationEngineProvider ValidationProvider { get; }

        public BindingMode BindingMode { get; }

        public IClock Clock { get; }

        private sealed class RuleServices : IServiceProvider
        {
            public object GetService(Type serviceType)
            {
                if (serviceType == typeof(IRequiredRule)) return new TestRequiredRule();
                if (serviceType == typeof(IMinValueRule)) return new TestMinValueRule();
                if (serviceType == typeof(IMaxValueRule)) return new TestMaxValueRule();
                if (serviceType == typeof(IGreaterThanRule)) return new TestGreaterThanRule();
                return null;
            }
        }
    }
}
