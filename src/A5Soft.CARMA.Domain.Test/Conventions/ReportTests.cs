using System;
using System.Globalization;
using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    public class ReportTests
    {
        private static readonly ConventionViolation Error = new ConventionViolation(typeof(CvCorrect), "A", "is wrong", "R1", ConventionSeverity.Error);
        private static readonly ConventionViolation Warning = new ConventionViolation(typeof(CvCorrect), "B", "is odd", "R2", ConventionSeverity.Warning);

        [Fact]
        public void ErrorsAndWarnings_Split()
        {
            var report = new ConventionReport("Types", new[] { Error, Warning, null });

            Assert.Equal(new[] { Error }, report.Errors);
            Assert.Equal(new[] { Warning }, report.Warnings);
            Assert.True(report.HasErrors);
            Assert.Equal(2, report.Count);
            Assert.Same(Warning, report[1]);
        }

        [Fact]
        public void For_KeepsTheRulesViolationsAndSuppressed()
        {
            var suppressed = new SuppressedViolation(new ConventionViolation(typeof(CvCorrect), "C", "is fine", "R1",
                ConventionSeverity.Error), "why", "target");
            var report = new ConventionReport("Types", new[] { Error, Warning }, new[] { suppressed }).For("r1");

            Assert.Equal("Types, rule r1", report.Subject);
            Assert.Equal(new[] { Error }, report);
            Assert.Same(suppressed, report.Suppressed.Single());
        }

        [Fact]
        public void Format_UpToTheMinimumSeverity()
        {
            var report = new ConventionReport(" Types ", new[] { Error, Warning });

            Assert.Contains("Types: 2 convention violation(s):", report.Format());
            Assert.Contains($"{typeof(CvCorrect)}: B: is odd [warning, R2]", report.Format());
            Assert.Contains("Types: 1 convention violation(s):", report.Format(ConventionSeverity.Error));
            Assert.Equal("Conventions: no convention violations", new ConventionReport(null, null).Format());
        }

        [Fact]
        public void ThrowIfErrors_OnlyWithErrors()
        {
            new ConventionReport("Types", new[] { Warning }).ThrowIfErrors();

            var ex = Assert.Throws<InvalidOperationException>(() => new ConventionReport("Types", new[] { Error, Warning }).ThrowIfErrors());
            Assert.Contains("is wrong", ex.Message);
            Assert.DoesNotContain("is odd", ex.Message);
        }
    }
}
