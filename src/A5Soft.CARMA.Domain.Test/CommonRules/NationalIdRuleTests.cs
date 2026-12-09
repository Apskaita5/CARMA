using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    public class NationalIdRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();
        private readonly TestNationalIdRule _rule = new TestNationalIdRule();

        public NationalIdRuleTests() => _context.WithRule<INationalIdRule>(_rule);

        [Fact]
        public void PersonFlag_TrueFalseAndInversed_PassedExactly()
        {
            Assert.Equal("NationalId:Person Id:True:LT",
                _context.Message(new CrIds { PersonId = " BAD ", IsPerson = true, Country = " LT " }, nameof(CrIds.PersonId)));
            Assert.Equal(string.Empty,
                _context.Message(new CrIds { PersonId = "OK1", IsPerson = false, Country = "LT" }, nameof(CrIds.PersonId)));
            Assert.Equal("NationalId:Company Id:False:LT",
                _context.Message(new CrIds { CompanyId = "BAD", IsPerson = true, Country = "LT" }, nameof(CrIds.CompanyId)));

            Assert.Equal(new[] { "BAD|True|LT", "OK1|False|LT", "BAD|False|LT" }, _rule.Calls);
        }

        [Fact]
        public void NullableFlagNotSet_Skipped()
        {
            Assert.Equal(string.Empty,
                _context.Message(new CrIds { MaybeId = "BAD", MaybePerson = null, Country = "LT" }, nameof(CrIds.MaybeId)));
            Assert.Empty(_rule.Calls);
            Assert.Equal("NationalId:Maybe Id:True:LT",
                _context.Message(new CrIds { MaybeId = "BAD", MaybePerson = true, Country = "LT" }, nameof(CrIds.MaybeId)));
        }

        [Fact]
        public void CountryBlankOrPadded_PassedTrimmedOrEmpty_BlankIdSkipped()
        {
            _context.Message(new CrIds { PersonId = "OK", IsPerson = true, Country = null }, nameof(CrIds.PersonId));
            _context.Message(new CrIds { PersonId = "OK", IsPerson = true, Country = "  ee " }, nameof(CrIds.PersonId));
            _context.Message(new CrIds { PersonId = "  ", IsPerson = true, Country = "LT" }, nameof(CrIds.PersonId));

            Assert.Equal(new[] { "OK|True|", "OK|True|ee" }, _rule.Calls);
        }

        [Fact]
        public void FlagOrCountryChange_RechecksTheId()
        {
            var engine = _context.Engine(typeof(CrIds));

            Assert.Contains(nameof(CrIds.PersonId), engine.GetDependentPropertyNames(nameof(CrIds.IsPerson)));
            Assert.Contains(nameof(CrIds.CompanyId), engine.GetDependentPropertyNames(nameof(CrIds.IsPerson)));
            Assert.Contains(nameof(CrIds.PersonId), engine.GetDependentPropertyNames(nameof(CrIds.Country)));
            Assert.Contains(nameof(CrIds.MaybeId), engine.GetDependentPropertyNames(nameof(CrIds.MaybePerson)));
        }
    }
}
