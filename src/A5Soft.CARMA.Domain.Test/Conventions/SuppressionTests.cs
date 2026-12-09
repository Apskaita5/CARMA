using System;
using System.Globalization;
using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    // the convention engine around the rules: suppressions, options, the report
    public class SuppressionTests
    {
        private static ConventionReport Run(params Type[] types) => ConventionRun.Run(CarmaRules.UnboundedText, types);

        [Fact]
        public void OnTheMember_Suppressed()
        {
            var report = Run(typeof(CvSuppressedOnMember));

            Assert.Empty(report);
            Assert.Equal($"{typeof(CvSuppressedOnMember)}.Free", report.Suppressed.Single().Target);
            Assert.Equal("a note of any length", report.Suppressed.Single().Justification);
        }

        [Fact]
        public void OnTheMembersDeclaringType_Suppressed()
        {
            var report = Run(typeof(CvSuppressedViaBase));

            Assert.Empty(report);
            Assert.Equal("declared by the base", report.Suppressed.Single().Justification);
        }

        [Fact]
        public void OnTheSubject_Suppressed()
        {
            var report = Run(typeof(CvSuppressedOnType));

            Assert.Empty(report);
            Assert.Equal(typeof(CvSuppressedOnType).ToString(), report.Suppressed.Single().Target);
        }

        [Fact]
        public void ByTheOptions_Suppressed()
        {
            var options = new ConventionOptions().Suppress(CarmaRules.UnboundedText, typeof(CvTexts), "legacy texts");

            var report = ConventionRun.Run(CarmaRules.UnboundedText, options, typeof(CvTexts));

            Assert.Empty(report);
            Assert.Equal(2, report.Suppressed.Count);
            Assert.All(report.Suppressed, s => Assert.Equal($"{typeof(CvTexts)} (options)", s.Target));
            Assert.Throws<ArgumentException>(() => new ConventionOptions().Suppress(CarmaRules.UnboundedText, typeof(CvTexts), " "));
        }

        [Fact]
        public void BlankJustification_SuppressesNothing_AndWarns()
        {
            var report = Run(typeof(CvSuppressionMisuse));

            Assert.Contains(report, v => v.Path == "Free" && v.Rule == CarmaRules.UnboundedText);
            Assert.Contains(report, v => v.Path == "Free" && v.Rule == CarmaRules.UnusedSuppression
                && v.Message == "suppresses rule Carma.UnboundedText without a justification, so it suppresses nothing");
        }

        [Fact]
        public void UnknownRule_Warns()
        {
            Assert.Contains(Run(typeof(CvSuppressionMisuse)), v => v.Path == "Limited"
                && v.Message == "suppresses rule 'App.NoSuchRule', which is not a known rule"
                && v.Severity == ConventionSeverity.Warning);
        }

        [Fact]
        public void UnusedSuppression_Warns()
        {
            Assert.Contains(Run(typeof(CvSuppressionMisuse)), v => v.Path == "Limited"
                && v.Message == "suppresses rule Carma.UnboundedText, which found nothing to suppress here: remove the suppression");
        }

        [Fact]
        public void UnusedSuppressionWarnings_Disabled_NotReported()
        {
            var options = new ConventionOptions();
            options.Disabled.Add(CarmaRules.UnusedSuppression);

            var report = ConventionRun.Run(CarmaRules.UnboundedText, options, typeof(CvSuppressionMisuse));

            Assert.DoesNotContain(report, v => v.Rule == CarmaRules.UnusedSuppression);
        }
    }
}
