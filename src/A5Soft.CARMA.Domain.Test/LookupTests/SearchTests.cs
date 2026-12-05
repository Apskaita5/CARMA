using System.Globalization;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.LookupTests
{
    public class SearchTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void BlankSearch_MatchesEverything(string search)
        {
            Assert.True(search.IsFoundInAny("x"));
            Assert.True(search.IsFoundInAny());
            Assert.True(search.IsFoundInAny(null));
        }

        [Theory]
        [InlineData("ac", true)]
        [InlineData("A1", true)]
        [InlineData("me", true)]
        [InlineData("zz", false)]
        public void FoundInAnyValue(string search, bool expected)
        {
            Assert.Equal(expected, search.IsFoundInAny("Acme", null, "", "A1"));
        }

        [Fact]
        public void NullAndEmptyValues_Skipped()
        {
            Assert.False("x".IsFoundInAny(null, "", "  "));
        }

        [Fact]
        public void CaseIgnored()
        {
            Assert.True("acme".IsFoundInAny("ACME Ltd"));
        }

        [Fact]
        public void AccentedLettersInOtherCase_Found()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("lt-LT");
                Assert.True("étude".IsFoundInAny("ÉTUDE"));
                Assert.True("š".IsFoundInAny("ŠIAULIAI"));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Fact]
        public void NoValues_NonBlankSearch_False()
        {
            Assert.False("x".IsFoundInAny());
            Assert.False("x".IsFoundInAny((string[])null));
        }

        [Fact]
        public void Substring_Found()
        {
            Assert.True("cm".IsFoundInAny("Acme"));
        }
    }
}
