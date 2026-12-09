using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    public class RulesImplementedRuleTests
    {
        private static ConventionReport Run(params System.Type[] types) => ConventionRun.Run(CarmaRules.RulesImplemented, types);

        [Fact]
        public void PropertyRuleWithoutImplementation_Error()
        {
            var violation = Run(typeof(CvUsesUnimplemented)).First();

            Assert.Equal(nameof(CvUsesUnimplemented.A), violation.Path);
            Assert.StartsWith($"uses rule {typeof(ICvUnimplementedRule).FullName}, which no checked type implements",
                violation.Message);
            Assert.Equal(ConventionSeverity.Error, violation.Severity);
        }

        [Fact]
        public void EntityRuleWithoutImplementation_Error()
        {
            var violation = Run(typeof(CvUsesUnimplementedEntity)).Single();

            Assert.Equal(string.Empty, violation.Path);
            Assert.Contains(typeof(ICvUnimplementedEntityRule).FullName, violation.Message);
        }

        [Fact]
        public void ImplementedInTheCheckedTypes_None()
        {
            Assert.Empty(Run(typeof(CvUsesRequired), typeof(CvCleanRequiredRule)));
        }

        [Fact]
        public void FrameworkBaseOnly_NotAnImplementation()
        {
            // the framework holds the abstract rule bases only: the app supplies the implementations
            Assert.Contains("IRequiredRule", Run(typeof(CvUsesRequired)).Single().Message);
        }

        [Fact]
        public void TwoPropertiesUsingOneMissingRule_EachUseReported()
        {
            Assert.Equal(new[] { nameof(CvUsesUnimplemented.A), nameof(CvUsesUnimplemented.B) },
                Run(typeof(CvUsesUnimplemented)).Select(v => v.Path));
        }

        [Fact]
        public void MissingRuleUsedByAnotherType_SuppressionStillUsed()
        {
            var report = Run(typeof(CvUsesUnimplemented), typeof(CvSuppressedUnimplemented));

            Assert.Equal(new[] { CarmaRules.RulesImplemented, CarmaRules.RulesImplemented }, report.Select(v => v.Rule));
            Assert.Single(report.Suppressed);
        }

        [Fact]
        public void SuppressedOnTheProperty_Suppressed()
        {
            var report = Run(typeof(CvSuppressedUnimplemented));

            Assert.Empty(report);
            Assert.Equal("implemented by the host", report.Suppressed.Single().Justification);
            Assert.Equal($"{typeof(CvSuppressedUnimplemented)}.A", report.Suppressed.Single().Target);
        }
    }
}
