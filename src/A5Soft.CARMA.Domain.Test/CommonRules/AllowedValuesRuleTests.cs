using System.Linq;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    // the enum and lookup allowed values rule bases, through the app rules of the fixtures
    public class AllowedValuesRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        public AllowedValuesRuleTests()
        {
            _context.WithRule<IVdRightsAllowedRule>(new VdRightsAllowedRule())
                .WithRule<IVdCustomerAllowedRule>(new VdCustomerAllowedRule());
        }

        [Fact]
        public void Enum_AllowedValue_Valid()
        {
            Assert.Equal(string.Empty, _context.Message(new VdConstraints { Rights = MdRights.Read }, nameof(VdConstraints.Rights)));
        }

        [Fact]
        public void Enum_DisallowedValue_BrokenWithItsName()
        {
            var broken = _context.Broken(new VdConstraints { Rights = MdRights.Admin }, nameof(VdConstraints.Rights));

            Assert.Equal("Allowed:Rights:Admin", broken.Single().Description);
            Assert.Equal(RuleSeverity.Error, broken.Single().Severity);
        }

        [Fact]
        public void FlagsValueWithADisallowedBit_BrokenNamingTheBit()
        {
            var broken = _context.Broken(new VdConstraints { Rights = MdRights.Read | MdRights.Write | MdRights.Admin },
                nameof(VdConstraints.Rights));

            Assert.Equal(new[] { "Allowed:Rights:Admin/Error", "Allowed:Rights:Write/Warning" },
                broken.Select(r => $"{r.Description}/{r.Severity}").OrderBy(s => s));
        }

        [Fact]
        public void Lookup_Disallowed_DescribedByTheLookup()
        {
            var xenon = new TestCustomerLookup("2", "Xenon");

            Assert.Equal("Allowed:Customer:" + xenon, _context.Message(new VdConstraints { Customer = xenon }, nameof(VdConstraints.Customer)));
            Assert.Equal(string.Empty, _context.Message(new VdConstraints { Customer = new TestCustomerLookup("1", "Acme") },
                nameof(VdConstraints.Customer)));
        }
    }
}
