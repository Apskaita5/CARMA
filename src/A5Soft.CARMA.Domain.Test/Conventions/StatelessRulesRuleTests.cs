using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    public class StatelessRulesRuleTests
    {
        private static ConventionReport Run(params System.Type[] types) => ConventionRun.Run(CarmaRules.StatelessRules, types);

        [Fact]
        public void InstanceFieldNotReadonly_Warning()
        {
            var violation = Run(typeof(CvStatefulRule)).Single();

            Assert.Equal("_count", violation.Path);
            Assert.Equal("is an instance field that is not readonly: a rule is shared by every entity, user and thread in " +
                "its lifetime, so it keeps no state", violation.Message);
            Assert.Equal(ConventionSeverity.Warning, violation.Severity);
        }

        [Fact]
        public void StaticFieldNotReadonly_Warning()
        {
            Assert.Equal("is a static field that is not readonly: a rule is shared by every entity, user and thread",
                Run(typeof(CvStaticStateRule)).Single().Message);
        }

        [Fact]
        public void ReadonlyFieldAndConstant_None()
        {
            Assert.Empty(Run(typeof(CvReadonlyRule)));
        }

        [Fact]
        public void AutoPropertyBackingField_Warning()
        {
            Assert.Equal("<Runs>k__BackingField", Run(typeof(CvAutoPropertyRule)).Single().Path);
        }

        [Fact]
        public void FieldInAnAppBaseClass_ReportedOnTheRule()
        {
            var violation = Run(typeof(CvDerivedRule)).Single();

            Assert.Equal(typeof(CvDerivedRule), violation.Subject);
            Assert.Equal("Counter", violation.Path);
        }

        [Fact]
        public void FieldsOfAFrameworkBase_None()
        {
            Assert.Empty(Run(typeof(CvCleanRequiredRule)));
        }

        [Fact]
        public void SuppressedOnTheField_Suppressed()
        {
            var report = Run(typeof(CvSuppressedStateRule));

            Assert.Empty(report);
            Assert.Equal("a thread-safe cache of compiled patterns", report.Suppressed.Single().Justification);
        }
    }
}
