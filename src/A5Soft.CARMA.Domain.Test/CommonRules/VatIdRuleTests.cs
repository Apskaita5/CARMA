using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    public class VatIdRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();
        private readonly TestVatIdRule _rule = new TestVatIdRule();

        public VatIdRuleTests() => _context.WithRule<IVatIdRule>(_rule);

        [Fact]
        public void WithCountryProperty_TrimmedCountry()
        {
            Assert.Equal("VatId:Vat:LT", _context.Message(new CrIds { Vat = " BAD ", Country = " LT " }, nameof(CrIds.Vat)));
            Assert.Equal(new[] { "BAD|LT" }, _rule.Calls);
        }

        [Fact]
        public void WithoutCountryProperty_EmptyCountry()
        {
            Assert.Equal(string.Empty, _context.Message(new CrIds { VatWithoutCountry = "OK1", Country = "LT" },
                nameof(CrIds.VatWithoutCountry)));
            Assert.Equal(new[] { "OK1|" }, _rule.Calls);
        }

        [Fact]
        public void CountryChange_RechecksTheVatId()
        {
            var engine = _context.Engine(typeof(CrIds));

            Assert.Contains(nameof(CrIds.Vat), engine.GetDependentPropertyNames(nameof(CrIds.Country)));
            Assert.DoesNotContain(nameof(CrIds.VatWithoutCountry), engine.GetDependentPropertyNames(nameof(CrIds.Country)));
        }
    }
}
