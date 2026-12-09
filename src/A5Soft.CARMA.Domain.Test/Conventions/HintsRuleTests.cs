using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    public class HintsRuleTests
    {
        private static ConventionReport Run(params System.Type[] types) => ConventionRun.Run(CarmaRules.DomainMetadataHints, types);

        [Theory]
        [InlineData(nameof(CvNeverFailing.Flag), "bool")]
        [InlineData(nameof(CvNeverFailing.Kind), "enum (CvKind)")]
        [InlineData(nameof(CvNeverFailing.Plain), "Guid (not a key reference)")]
        [InlineData(nameof(CvNeverFailing.Span), "TimeSpan")]
        [InlineData(nameof(CvNeverFailing.Stamp), "DateTimeOffset")]
        [InlineData(nameof(CvNeverFailing.Letter), "char")]
        public void Required_OnANonNullableValueThatCannotBeEmpty_Warning(string property, string described)
        {
            var violation = Run(typeof(CvNeverFailing)).Single(v => v.Path == property);

            Assert.Equal($"[Required] can never fail on a non-nullable {described}: make the property nullable, or use a " +
                "range or sanity rule", violation.Message);
            Assert.Equal(ConventionSeverity.Warning, violation.Severity);
            Assert.Equal(CarmaRules.DomainMetadataHints, violation.Rule);
        }

        [Fact]
        public void Required_GuidKeyAndNullable_NoWarning()
        {
            var paths = Run(typeof(CvNeverFailing)).Select(v => v.Path).ToList();

            Assert.Equal(6, paths.Count);
            Assert.DoesNotContain(nameof(CvNeverFailing.Key), paths);
            Assert.DoesNotContain(nameof(CvNeverFailing.MaybeFlag), paths);
        }

        [Fact]
        public void SingleUseRuleRedeclaredOnAnInterface_Warning_MultipleUseRuleTwice_None()
        {
            var report = Run(typeof(CvRedeclared));

            Assert.Equal("carries [MaxLength] 2 times, declared again on an interface or a base class: every one runs, keep one",
                report.Single(v => v.Path == nameof(CvRedeclared.Code)).Message);
            Assert.DoesNotContain(report, v => v.Path == nameof(CvRedeclared.Rights));
        }

        [Fact]
        public void MethodDescription_OnPrivateAndStaticMethods_Warnings()
        {
            var report = Run(typeof(CvRedeclared));

            Assert.Equal("[MethodDescription] on a non-public method, which metadata never reads (public instance methods only)",
                report.Single(v => v.Path == "Hidden").Message);
            Assert.Equal("[MethodDescription] on a static method, which metadata never reads (public instance methods only)",
                report.Single(v => v.Path == nameof(CvRedeclared.Shared)).Message);
            Assert.DoesNotContain(report, v => v.Path == nameof(CvRedeclared.Approve));
        }
    }
}
