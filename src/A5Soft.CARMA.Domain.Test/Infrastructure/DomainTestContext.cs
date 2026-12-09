using System;
using System.Collections.Generic;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    /// <summary>
    /// A domain context for tests: the default metadata and validation providers, with the test rule
    /// implementations (fixed English messages, no resources). <see cref="WithRule{TInterface}"/> replaces or adds a
    /// rule implementation before the first engine is built.
    /// </summary>
    public sealed class DomainTestContext : IDomainContext
    {
        private readonly Dictionary<Type, Func<IValidationRule>> _rules = new Dictionary<Type, Func<IValidationRule>>();

        public DomainTestContext(BindingMode bindingMode = BindingMode.WinForms, IClock clock = null)
        {
            Clock = clock ?? new TestClock();
            MetadataProvider = new DefaultMetadataProvider();
            ValidationProvider = new DefaultValidationEngineProvider(MetadataProvider,
                new ServiceProviderRuleProvider(new RuleServices(_rules)));
            BindingMode = bindingMode;

            Add<IRequiredRule>(() => new TestRequiredRule());
            Add<IMinValueRule>(() => new TestMinValueRule());
            Add<IMaxValueRule>(() => new TestMaxValueRule());
            Add<IGreaterThanRule>(() => new TestGreaterThanRule());
            Add<ILessThanRule>(() => new TestLessThanRule());
            Add<IEqualToRule>(() => new TestEqualToRule());
            Add<IMaxLengthRule>(() => new TestMaxLengthRule());
            Add<IMinLengthRule>(() => new TestMinLengthRule());
            Add<IExactLengthRule>(() => new TestExactLengthRule());
            Add<IAtLeastOneRequiredRule>(() => new TestAtLeastOneRequiredRule());
            Add<INotBothSetRule>(() => new TestNotBothSetRule());
            Add<IItemCountRule>(() => new TestItemCountRule());
            Add<IDateSanityRule>(() => new TestDateSanityRule(Clock));
            Add<ISamePeriodRule>(() => new TestSamePeriodRule(Clock));
            Add<IEmailAddressRule>(() => new TestEmailAddressRule());
            Add<IUrlRule>(() => new TestUrlRule());
            Add<IIbanRule>(() => new TestIbanRule());
            Add<IPhoneNumberRule>(() => new TestPhoneNumberRule());
            Add<INationalIdRule>(() => new TestNationalIdRule());
            Add<IVatIdRule>(() => new TestVatIdRule());
            Add<IFileExtensionRule>(() => new TestFileExtensionRule());
            Add<IMaxFileSizeRule>(() => new TestMaxFileSizeRule());
        }

        public IMetadataProvider MetadataProvider { get; }

        public IValidationEngineProvider ValidationProvider { get; }

        public BindingMode BindingMode { get; }

        public IClock Clock { get; }

        /// <summary>
        /// Replaces or adds the implementation of a rule interface; a new instance is not created per resolution.
        /// </summary>
        public DomainTestContext WithRule<TInterface>(IValidationRule rule) where TInterface : IValidationRule
        {
            if (null == rule) throw new ArgumentNullException(nameof(rule));
            _rules[typeof(TInterface)] = () => rule;
            return this;
        }

        /// <summary>
        /// Removes the implementation of a rule interface (to test a rule that is not configured).
        /// </summary>
        public DomainTestContext WithoutRule<TInterface>() where TInterface : IValidationRule
        {
            _rules.Remove(typeof(TInterface));
            return this;
        }

        /// <summary>
        /// Gets the validation engine of a type.
        /// </summary>
        public IValidationEngine Engine(Type entityType) => ValidationProvider.GetValidationEngine(entityType);

        /// <summary>
        /// Gets the broken rules of a property of an instance (a POCO or a domain object).
        /// </summary>
        public IReadOnlyCollection<BrokenRule> Broken(object instance, string propertyName)
            => Engine(instance.GetType()).GetBrokenRules(instance, propertyName);

        /// <summary>
        /// Gets the descriptions of the broken rules of a property, joined by "; " (empty if none).
        /// </summary>
        public string Message(object instance, string propertyName)
            => string.Join("; ", System.Linq.Enumerable.Select(Broken(instance, propertyName), r => r.Description));

        private void Add<TInterface>(Func<IValidationRule> factory) => _rules[typeof(TInterface)] = factory;

        private sealed class RuleServices : IServiceProvider
        {
            private readonly Dictionary<Type, Func<IValidationRule>> _rules;

            public RuleServices(Dictionary<Type, Func<IValidationRule>> rules) => _rules = rules;

            public object GetService(Type serviceType)
                => _rules.TryGetValue(serviceType, out var factory) ? factory() : null;
        }
    }
}
