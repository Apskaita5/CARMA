using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    public class UnboundedTextRuleTests
    {
        private static ConventionReport Run(params System.Type[] types) => ConventionRun.Run(CarmaRules.UnboundedText, types);

        [Fact]
        public void SettableStringWithoutALimit_Warning()
        {
            var violation = Run(typeof(CvTexts)).First(v => v.Path == nameof(CvTexts.Free));

            Assert.Equal("is a settable string without [MaxLength] or [ExactLength]: a value longer than the storage holds " +
                "fails only when saved", violation.Message);
            Assert.Equal(ConventionSeverity.Warning, violation.Severity);
        }

        [Fact]
        public void WithMaxLength_None()
        {
            Assert.DoesNotContain(Run(typeof(CvTexts)), v => v.Path == nameof(CvTexts.Limited));
        }

        [Fact]
        public void WithExactLength_None()
        {
            Assert.DoesNotContain(Run(typeof(CvTexts)), v => v.Path == nameof(CvTexts.Exact));
        }

        [Fact]
        public void ReadOnlyString_None()
        {
            Assert.DoesNotContain(Run(typeof(CvTexts)), v => v.Path == nameof(CvTexts.Calculated));
        }

        [Fact]
        public void StringOfANonDomainType_None()
        {
            Assert.Empty(Run(typeof(CvPocoText)));
        }

        [Fact]
        public void MultilineTextWithoutALimit_Warning()
        {
            Assert.Equal(new[] { nameof(CvTexts.Free), nameof(CvTexts.Notes) },
                Run(typeof(CvTexts)).Select(v => v.Path).OrderBy(p => p));
        }
    }
}
