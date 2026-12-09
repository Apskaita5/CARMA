using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    public class UrlRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Theory]
        [InlineData("https://example.lt/path?q=1&x=2", "")]
        [InlineData("https://exa mple.lt", "Url:Url")]
        [InlineData("javascript:alert(1)", "Url:Url")]
        [InlineData("http://", "Url:Url")]
        [InlineData("ftp://files.example.lt/a.txt", "")]
        [InlineData("mailto:a@b.lt", "Url:Url")]
        public void AbsoluteHttpHttpsOrFtpWithAHost(string value, string expected)
        {
            Assert.Equal(expected, _context.Message(new CrFormats { Url = value }, nameof(CrFormats.Url)));
            Assert.Equal(expected.Length < 1, UrlRuleBase.IsValidUrl(value));
        }
    }
}
