using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Validation
{
    public class EngineProviderTests
    {
        /// <summary>
        /// Resolves the test rules and counts the resolutions.
        /// </summary>
        private sealed class CountingRuleProvider : IRuleProvider
        {
            public int Resolutions { get; private set; }

            public IValidationRule ResolveRule(Type ruleInterfaceType)
            {
                Resolutions++;
                if (ruleInterfaceType == typeof(IRequiredRule)) return new TestRequiredRule();
                if (ruleInterfaceType == typeof(IGreaterThanRule)) return new TestGreaterThanRule();
                throw new InvalidOperationException($"{ruleInterfaceType.Name} is not configured.");
            }
        }

        [Fact]
        public void GetValidationEngine_SameTypeTwice_SameEngine()
        {
            var provider = new DomainTestContext().ValidationProvider;

            Assert.Same(provider.GetValidationEngine(typeof(VdPoco)), provider.GetValidationEngine<VdPoco>());
            Assert.Throws<ArgumentNullException>(() => provider.GetValidationEngine(null));
        }

        [Fact]
        public void TwoProviders_DifferentEngines_SameMetadata()
        {
            var metadata = new DefaultMetadataProvider();
            var first = new DefaultValidationEngineProvider(metadata, new CountingRuleProvider());
            var second = new DefaultValidationEngineProvider(metadata, new CountingRuleProvider());

            var firstEngine = first.GetValidationEngine(typeof(VdPoco));
            var secondEngine = second.GetValidationEngine(typeof(VdPoco));

            Assert.NotSame(firstEngine, secondEngine);
            Assert.Same(firstEngine.EntityMetadata, secondEngine.EntityMetadata);
        }

        [Fact]
        public void RuleNotRegistered_EngineCreationThrows_NamingRuleAndEntity()
        {
            var context = new DomainTestContext().WithoutRule<IRequiredRule>();

            var ex = Assert.Throws<InvalidOperationException>(() => context.Engine(typeof(VdPoco)));

            Assert.Contains($"Validation rule of type {typeof(IRequiredRule).FullName} required by " +
                $"{typeof(VdPoco).FullName} cannot be resolved in this scope", ex.Message);
            Assert.Contains("is not configured in the IoC container", ex.Message);
        }

        [Fact]
        public void EngineForALookup_ThrowsArgumentException()
        {
            var ex = Assert.Throws<ArgumentException>(() => new DomainTestContext().Engine(typeof(CustomerLookup)));

            Assert.Contains("Cannot create validation engine for reference to an entity", ex.Message);
        }

        [Fact]
        public void ScopedRules_ResolvedOncePerProvider()
        {
            var metadata = new DefaultMetadataProvider();
            var firstRules = new CountingRuleProvider();
            var secondRules = new CountingRuleProvider();
            var first = new DefaultValidationEngineProvider(metadata, firstRules);
            var second = new DefaultValidationEngineProvider(metadata, secondRules);

            first.GetValidationEngine(typeof(VdRange));
            first.GetValidationEngine(typeof(VdRange));
            second.GetValidationEngine(typeof(VdRange));

            Assert.Equal(2, firstRules.Resolutions);   // the required and the greater than rules, once
            Assert.Equal(2, secondRules.Resolutions);
        }

        [Fact]
        public void ConcurrentRequests_OneEngineReturnedToAll()
        {
            var provider = new DomainTestContext().ValidationProvider;
            var engines = new ConcurrentBag<IValidationEngine>();

            Parallel.For(0, 50, _ => engines.Add(provider.GetValidationEngine(typeof(VdPoco))));

            Assert.Single(engines.Distinct());
        }
    }
}
