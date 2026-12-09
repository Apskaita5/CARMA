using System;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Helpers
{
    public class TextSanitizerTests
    {
        [Theory]
        [InlineData(null, "")]
        [InlineData("", "")]
        [InlineData("  Ann   Lee  ", "Ann Lee")]
        [InlineData("Ann\tLee", "Ann Lee")]
        [InlineData("Ann\r\nLee\nX\rY\u0085Z\u2028W\u2029V", "Ann Lee X Y Z W V")]
        [InlineData("Ann\u00A0Lee\u2007X\u202FY\u3000Z", "Ann Lee X Y Z")]
        [InlineData("A\u0000B\u0007C\u001BD\u007FE\u0090F", "ABCDEF")]
        [InlineData("A\u200BB\u2060C\uFEFFD\u00ADE", "ABCDE")]
        [InlineData("admin\u202Egpj.exe", "admingpj.exe")]
        [InlineData("A\u200EB\u200FC\u061CD\u202AE\u202CF\u2066G\u2069H", "ABCDEFGH")]
        [InlineData("\u200B \u00A0\t", "")]
        public void SingleLine(string value, string expected)
        {
            Assert.Equal(expected, TextSanitizer.Sanitize(value, TextSanitizing.SingleLine));
        }

        [Theory]
        [InlineData(null, "")]
        [InlineData("\r\n  \n", "")]
        [InlineData("a\nb", "a\r\nb")]
        [InlineData("a\rb\r\nc\u2028d", "a\r\nb\r\nc\r\nd")]
        [InlineData("\n\n  first  \n\n  second\t\n\n", "first\r\n\r\n  second")]
        [InlineData("a\tb\u0007\u200Bc", "a\tbc")]
        [InlineData("a\u00A0 b", "a  b")]
        public void MultiLine(string value, string expected)
        {
            Assert.Equal(expected, TextSanitizer.Sanitize(value, TextSanitizing.MultiLine));
        }

        [Fact]
        public void None_TextAsGiven_NullIsEmpty()
        {
            Assert.Equal(" a\u200B\n ", TextSanitizer.Sanitize(" a\u200B\n ", TextSanitizing.None));
            Assert.Equal(string.Empty, TextSanitizer.Sanitize(null, TextSanitizing.None));
        }

        [Fact]
        public void Composed_DecomposedLetterEqualsTheComposedOne()
        {
            // "e" with a combining dot above, and "\u0117" as one character
            var decomposed = "Vytaute\u0307";

            Assert.Equal("Vytaut\u0117", TextSanitizer.Sanitize(decomposed, TextSanitizing.SingleLine));
            Assert.Equal("Vytaut\u0117", TextSanitizer.Sanitize(decomposed, TextSanitizing.MultiLine));
        }

        [Fact]
        public void Surrogates_PairsKept_UnpairedRemoved()
        {
            var emoji = "\uD83D\uDE00";

            Assert.Equal("a" + emoji + "b", TextSanitizer.Sanitize("a" + emoji + "b", TextSanitizing.SingleLine));
            Assert.Equal("ab", TextSanitizer.Sanitize("a\uD83Db", TextSanitizing.SingleLine));
            Assert.Equal("ab", TextSanitizer.Sanitize("a\uDE00b", TextSanitizing.SingleLine));
            Assert.Equal("a", TextSanitizer.Sanitize("a\uD83D", TextSanitizing.MultiLine));
        }

        [Fact]
        public void Joiners_Kept()
        {
            // a family emoji and a Persian word need them
            var text = "\uD83D\uDC68\u200D\uD83D\uDC69 \u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645";

            Assert.Equal(text, TextSanitizer.Sanitize(text, TextSanitizing.SingleLine));
        }

        [Theory]
        [InlineData(TextSanitizing.SingleLine)]
        [InlineData(TextSanitizing.MultiLine)]
        public void Idempotent(TextSanitizing sanitizing)
        {
            var text = " \u200BA\u00A0\u00A0b\r\n\r\nc\u0007  d\u2028e\u0301 \t\n";

            var once = TextSanitizer.Sanitize(text, sanitizing);

            Assert.Equal(once, TextSanitizer.Sanitize(once, sanitizing));
        }

        [Fact]
        public void UnknownMode_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TextSanitizer.Sanitize("a", (TextSanitizing)7));
        }
    }
}
