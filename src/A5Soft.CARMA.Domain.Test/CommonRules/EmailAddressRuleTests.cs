using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    public class EmailAddressRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Theory]
        [InlineData("j.doe+x@mail.example.lt", "")]
        [InlineData("a@b", "EmailAddress:Email")]
        [InlineData("a b@c.lt", "EmailAddress:Email")]
        [InlineData("a@b.lt\r\nBcc: x@y.lt", "EmailAddress:Email")]
        [InlineData("a\u0001@b.lt", "EmailAddress:Email")]
        [InlineData("a@b..lt", "EmailAddress:Email")]
        [InlineData("a@b.lt,c@d.lt", "EmailAddress:Email")]
        [InlineData("   ", "")]
        public void Single_SafeForAMailHeader(string value, string expected)
        {
            Assert.Equal(expected, _context.Message(new CrFormats { Email = value }, nameof(CrFormats.Email)));
        }

        [Theory]
        [InlineData("a@b.lt, c@d.lt; ;e@f.lt", "")]
        [InlineData("a@b.lt; c@d", "EmailAddress:Emails")]
        [InlineData(" ; , ", "EmailAddress:Emails")]
        public void Multiple_EveryItemValid_EmptyItemsSkipped(string value, string expected)
        {
            Assert.Equal(expected, _context.Message(new CrFormats { Emails = value }, nameof(CrFormats.Emails)));
        }
    }
}
