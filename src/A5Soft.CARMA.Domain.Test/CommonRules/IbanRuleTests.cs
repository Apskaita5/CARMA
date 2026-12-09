using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    public class IbanRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Theory]
        [InlineData("gb82 west 1234 5698 7654 32", "")]
        [InlineData("GB82 WEST 1234 5698 7654 33", "Iban:Iban")]
        [InlineData("GB82WEST123456", "Iban:Iban")]
        [InlineData("GB82WEST1234569876543212345678901234", "Iban:Iban")]
        [InlineData("GB8!WEST12345698765432", "Iban:Iban")]
        public void ChecksumLengthAndCharacters(string value, string expected)
        {
            Assert.Equal(expected, _context.Message(new CrFormats { Iban = value }, nameof(CrFormats.Iban)));
        }

        [Fact]
        public void AllowedCountries_MatchedIgnoringCaseAndSpaces()
        {
            Assert.Equal("Iban.Country:Local Iban:DE",
                _context.Message(new CrFormats { LocalIban = "DE89 3704 0044 0532 0130 00" }, nameof(CrFormats.LocalIban)));
            Assert.Equal(string.Empty,
                _context.Message(new CrFormats { LocalIban = "GB82 WEST 1234 5698 7654 32" }, nameof(CrFormats.LocalIban)));
            Assert.Equal(string.Empty,
                _context.Message(new CrFormats { LocalIban = "LT12 1000 0111 0100 1000" }, nameof(CrFormats.LocalIban)));
            Assert.Equal("GB82WEST12345698765432", IbanRuleBase.Normalize(" gb82 west 1234 5698 7654 32 "));
            Assert.True(IbanRuleBase.IsValidIban("DE89370400440532013000"));
            Assert.False(IbanRuleBase.IsValidIban(null));
        }
    }
}
