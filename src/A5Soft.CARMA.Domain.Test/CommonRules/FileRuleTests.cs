using System.Linq;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    // FileExtension and MaxFileSize
    public class FileRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Theory]
        [InlineData("PDF", "")]
        [InlineData(".pdf", "")]
        [InlineData(".gz", "")]
        [InlineData("doc", "FileExtension:doc:pdf, gzip")]
        [InlineData(" ", "")]
        public void Extension_AllowedTypes(string value, string expected)
        {
            Assert.Equal(expected, _context.Message(new CrFiles { Extension = value }, nameof(CrFiles.Extension)));
        }

        [Fact]
        public void Size_AtTheLimit_Valid()
        {
            Assert.Equal(string.Empty, _context.Message(new CrFiles { Size = 2L * 1024 * 1024 }, nameof(CrFiles.Size)));
        }

        [Fact]
        public void Size_OverTheLimit_MessageInMB()
        {
            Assert.Equal("MaxFileSize:3.5:2", _context.Message(new CrFiles { Size = 3670016 }, nameof(CrFiles.Size)));
        }

        [Fact]
        public void NullableIntSize_NullValid_SeverityKept()
        {
            Assert.Equal(string.Empty, _context.Message(new CrFiles { SmallSize = null }, nameof(CrFiles.SmallSize)));
            Assert.Equal(RuleSeverity.Warning,
                _context.Broken(new CrFiles { SmallSize = 2000000 }, nameof(CrFiles.SmallSize)).Single().Severity);
        }
    }
}
