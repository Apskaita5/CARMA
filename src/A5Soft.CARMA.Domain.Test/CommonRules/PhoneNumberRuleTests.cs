using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    public class PhoneNumberRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Theory]
        [InlineData("+370 (5) 212-3456", "")]
        [InlineData("370+5 212 3456", "PhoneNumber:Phone")]
        [InlineData("123456", "PhoneNumber:Phone")]
        [InlineData("1234567890123456", "PhoneNumber:Phone")]
        [InlineData("+370 ((5)) 2123456", "PhoneNumber:Phone")]
        [InlineData("+37052123456; 8 612 34567", "PhoneNumber:Phone")]
        public void Single(string value, string expected)
        {
            Assert.Equal(expected, _context.Message(new CrFormats { Phone = value }, nameof(CrFormats.Phone)));
        }

        [Fact]
        public void Multiple_AllowedWithTheFlag()
        {
            Assert.Equal(string.Empty,
                _context.Message(new CrFormats { Phones = "+37052123456; 8 612 34567, " }, nameof(CrFormats.Phones)));
            Assert.Equal("PhoneNumber:Phones",
                _context.Message(new CrFormats { Phones = "+37052123456; 12" }, nameof(CrFormats.Phones)));
            Assert.False(PhoneNumberRuleBase.IsValidPhoneNumber(" ", true));
        }
    }
}
