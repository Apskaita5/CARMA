using System;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Validation
{
    public class RuleEnabledTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void EnabledPropertyNamingANonBoolProperty_ViolationAtMetadataBuild()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => _context.Engine(typeof(VdEnabledNotBool)));

            Assert.Contains("Name: [Required] names EnabledProperty Level, which is not of type bool", ex.Message);
        }

        [Fact]
        public void EnabledPropertyWithoutMetadata_Violation()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => _context.Engine(typeof(VdEnabledNoMetadata)));

            Assert.Contains("Name: [Required] names EnabledProperty Hidden, which is not a property of the type with metadata",
                ex.Message);
        }

        [Fact]
        public void EnabledInversed_RuleRunsWhenThePropertyIsFalse()
        {
            Assert.Single(_context.Broken(new VdPoco { CheckCode = false }, nameof(VdPoco.Alias)));
            Assert.Empty(_context.Broken(new VdPoco { CheckCode = true }, nameof(VdPoco.Alias)));
        }
    }
}
