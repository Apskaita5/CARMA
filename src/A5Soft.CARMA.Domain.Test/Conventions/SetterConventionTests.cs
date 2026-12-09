using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    // the checks added to TrackedSetters (round orders, identities, suspensions) and DomainMetadataHints (entity rules
    // without related properties)
    public class SetterConventionTests
    {
        private static string Of(ConventionReport report, string path)
            => string.Join(" | ", report.Where(v => v.Path == path).Select(v => v.Message));

        [Theory]
        [InlineData(nameof(CvRoundOrder.Wrong), 4, 2)]
        [InlineData(nameof(CvRoundOrder.WrongDouble), 2, 3)]
        [InlineData(nameof(CvRoundOrder.WrongFloat), 12, 1)]
        public void RoundOrder_ConstantOtherThanTheDataKinds_Error(string property, int digits, int roundOrder)
        {
            var report = ConventionRun.Run(CarmaRules.TrackedSetters, typeof(CvRoundOrder));
            var violation = report.Single(v => v.Path == property);

            Assert.Equal($"passes round order {digits} to SetPropertyValue, while its [DataKind] declares " +
                $"{roundOrder}: the value is compared and stored at one precision and validated and shown at another",
                violation.Message);
            Assert.Equal(ConventionSeverity.Error, violation.Severity);
        }

        [Fact]
        public void RoundOrder_FitNotDeclaredOrNotAConstantAfterTheValue_NoError()
        {
            var report = ConventionRun.Run(CarmaRules.TrackedSetters, typeof(CvRoundOrder));

            Assert.Equal(3, report.Count);
            Assert.Empty(Of(report, nameof(CvRoundOrder.Fit)));
            Assert.Empty(Of(report, nameof(CvRoundOrder.NoRoundOrder)));
            Assert.Empty(Of(report, nameof(CvRoundOrder.Computed)));
        }

        [Fact]
        public void Identity_BySetObjectPropertyValue_Error_BySetPropertyValue_None()
        {
            var report = ConventionRun.Run(CarmaRules.TrackedSetters, typeof(CvIdentitySetter));

            Assert.Equal("sets an identity (DomainEntityIdentity<Customer>) by SetObjectPropertyValue, which compares by " +
                "instance (an equal identity marks the object dirty): set it by SetPropertyValue, which compares " +
                "identities by value", Of(report, nameof(CvIdentitySetter.ByObject)));
            Assert.Empty(Of(report, nameof(CvIdentitySetter.ByValue)));
            Assert.Single(report);
        }

        [Theory]
        [InlineData(nameof(CvSuspensions.Dropped), "SuspendValidation", "validation")]
        [InlineData(nameof(CvSuspensions.Kept), "SuspendBindings", "notifications")]
        [InlineData(nameof(CvSuspensions.DisposedWithoutFinally), "SuspendValidation", "validation")]
        public void Suspension_NotDisposedInAFinally_Warning(string method, string suspension, string without)
        {
            var report = ConventionRun.Run(CarmaRules.TrackedSetters, typeof(CvSuspensions));
            var violation = report.Single(v => v.Path == method);

            Assert.Equal($"does not dispose the result of {suspension}() in a finally block: use a using statement, " +
                $"or the object is left without {without} when anything throws", violation.Message);
            Assert.Equal(ConventionSeverity.Warning, violation.Severity);
            Assert.Equal(CarmaRules.TrackedSetters, violation.Rule);
        }

        [Fact]
        public void Suspension_UsingStatementDeclarationOrReturned_NoWarning()
        {
            var report = ConventionRun.Run(CarmaRules.TrackedSetters, typeof(CvSuspensions));

            Assert.Equal(3, report.Count);
            Assert.Empty(Of(report, nameof(CvSuspensions.Using)));
            Assert.Empty(Of(report, nameof(CvSuspensions.UsingDeclaration)));
            Assert.Empty(Of(report, nameof(CvSuspensions.Returned)));
        }

        [Fact]
        public void EntityRule_WithoutRelatedProperties_Warning_WithThem_None()
        {
            var report = ConventionRun.Run(CarmaRules.DomainMetadataHints, typeof(VdAnyPeriod),
                typeof(VdRelatedPeriod));

            var violation = Assert.Single(report);
            Assert.Equal(typeof(VdAnyPeriod), violation.Subject);
            Assert.Equal("[PeriodOrder] declares no RelatedProperties: the rule runs again on every property change " +
                "(every keystroke of a bound GUI); list the properties it reads", violation.Message);
            Assert.Equal(ConventionSeverity.Warning, violation.Severity);
        }
    }
}
