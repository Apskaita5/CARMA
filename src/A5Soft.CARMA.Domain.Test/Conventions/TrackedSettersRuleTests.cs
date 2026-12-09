using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    public class TrackedSettersRuleTests
    {
        private static readonly ConventionReport Report = ConventionRun.Run(CarmaRules.TrackedSetters, typeof(CvSetterFixtures));

        private static string Of(string property)
            => string.Join(" | ", Report.Where(v => v.Path == property).Select(v => v.Message));

        [Fact]
        public void SetterTrackingNothing_Error()
        {
            Assert.Equal("has a setter that calls no value setter (Set…PropertyValue) nor PropertyHasChanged: its changes " +
                "are not tracked", Of(nameof(CvSetterFixtures.Untracked)));
            Assert.All(Report, v => Assert.Equal(ConventionSeverity.Error, v.Severity));
        }

        [Fact]
        public void WrongPropertyNameLiteral_Error()
        {
            Assert.Equal("passes property name \"Other\" to SetPropertyValue, while it sets property Named",
                Of(nameof(CvSetterFixtures.Named)));
        }

        [Fact]
        public void StoresAnotherFieldThanTheGetterReturns_Error()
        {
            Assert.Equal("stores field _second, while its getter returns field _first", Of(nameof(CvSetterFixtures.First)));
        }

        [Fact]
        public void ChildSetWithoutSetChildPropertyValue_Error()
        {
            Assert.Equal("sets a child (field _address is marked [ChildField]) without SetChildPropertyValue: the child is " +
                "not hooked (no parent, nothing cascades)", Of(nameof(CvSetterFixtures.Address)));
        }

        [Fact]
        public void LookupSetBySetObjectPropertyValue_Error()
        {
            Assert.Equal("sets a lookup (CustomerLookup) by SetObjectPropertyValue: set it by SetLookupPropertyValue, which " +
                "compares lookups by the entity they reference", Of(nameof(CvSetterFixtures.Customer)));
        }

        [Fact]
        public void TrackingThroughAPrivateHelper_None()
        {
            Assert.Equal(string.Empty, Of(nameof(CvSetterFixtures.Helped)));
        }

        [Fact]
        public void AbstractSetterSkipped_OverrideChecked()
        {
            Assert.Equal(string.Empty, Of(nameof(CvSetterFixtures.Abstract)));
            Assert.Equal(5, Report.Count);
        }
    }
}
