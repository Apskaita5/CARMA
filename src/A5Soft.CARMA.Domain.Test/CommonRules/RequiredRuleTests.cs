using System;
using System.Collections.Generic;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    public class RequiredRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private bool IsBroken(CrRequired poco, string property) => _context.Message(poco, property).Length > 0;

        [Theory]
        [InlineData(null, true)]
        [InlineData("", true)]
        [InlineData(" \t", true)]
        [InlineData("a", false)]
        public void Text_BlankIsBroken(string value, bool broken)
        {
            Assert.Equal(broken, IsBroken(new CrRequired { Text = value }, nameof(CrRequired.Text)));
            Assert.Equal(broken ? "Text required" : string.Empty, _context.Message(new CrRequired { Text = value }, nameof(CrRequired.Text)));
        }

        [Fact]
        public void AllowEmptyStrings_EmptyAndBlankPass_NullBroken()
        {
            Assert.False(IsBroken(new CrRequired { AllowEmpty = "" }, nameof(CrRequired.AllowEmpty)));
            Assert.False(IsBroken(new CrRequired { AllowEmpty = "  " }, nameof(CrRequired.AllowEmpty)));
            Assert.True(IsBroken(new CrRequired { AllowEmpty = null }, nameof(CrRequired.AllowEmpty)));
        }

        [Fact]
        public void Numbers_ZeroAndNegativeBroken_UnlessAllowNegative()
        {
            Assert.True(IsBroken(new CrRequired { Count = 0 }, nameof(CrRequired.Count)));
            Assert.True(IsBroken(new CrRequired { Count = -1 }, nameof(CrRequired.Count)));
            Assert.False(IsBroken(new CrRequired { Count = 1 }, nameof(CrRequired.Count)));
            Assert.False(IsBroken(new CrRequired { Signed = -1 }, nameof(CrRequired.Signed)));
            Assert.True(IsBroken(new CrRequired { Signed = 0 }, nameof(CrRequired.Signed)));
        }

        [Theory]
        [InlineData("0.004", true)]
        [InlineData("0.005", false)]
        [InlineData("-1", true)]
        public void Decimal_RoundedToSignificantDigits(string value, bool broken)
        {
            Assert.Equal(broken, IsBroken(new CrRequired { Amount = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture) },
                nameof(CrRequired.Amount)));
        }

        [Fact]
        public void Decimal_MoreDigits_SmallerValuesPass_DoubleNaNBroken()
        {
            Assert.False(IsBroken(new CrRequired { Precise = 0.004m }, nameof(CrRequired.Precise)));
            Assert.True(IsBroken(new CrRequired { Precise = 0.0004m }, nameof(CrRequired.Precise)));
            Assert.True(IsBroken(new CrRequired { Ratio = double.NaN }, nameof(CrRequired.Ratio)));
            Assert.True(IsBroken(new CrRequired { Ratio = double.PositiveInfinity }, nameof(CrRequired.Ratio)));
            Assert.False(IsBroken(new CrRequired { Ratio = 0.01 }, nameof(CrRequired.Ratio)));
        }

        [Fact]
        public void Guid_EmptyBrokenOnlyAsAKey()
        {
            Assert.False(IsBroken(new CrRequired { Plain = Guid.Empty }, nameof(CrRequired.Plain)));
            Assert.True(IsBroken(new CrRequired { KeyGuid = Guid.Empty }, nameof(CrRequired.KeyGuid)));
            Assert.False(IsBroken(new CrRequired { KeyGuid = Guid.NewGuid() }, nameof(CrRequired.KeyGuid)));
        }

        [Fact]
        public void KeyReferences_IntegralLookupAndText()
        {
            Assert.True(IsBroken(new CrRequired { KeyInt = 0 }, nameof(CrRequired.KeyInt)));
            Assert.True(IsBroken(new CrRequired { KeyInt = null }, nameof(CrRequired.KeyInt)));
            Assert.False(IsBroken(new CrRequired { KeyInt = 3 }, nameof(CrRequired.KeyInt)));
            Assert.True(IsBroken(new CrRequired { KeyLong = -1 }, nameof(CrRequired.KeyLong)));
            Assert.False(IsBroken(new CrRequired { KeyULong = ulong.MaxValue }, nameof(CrRequired.KeyULong)));
            Assert.True(IsBroken(new CrRequired { KeyText = " " }, nameof(CrRequired.KeyText)));
            Assert.False(IsBroken(new CrRequired { KeyText = "0" }, nameof(CrRequired.KeyText)));
            Assert.False(IsBroken(new CrRequired { KeyLookup = new TestCustomerLookup("c1", "C") }, nameof(CrRequired.KeyLookup)));
            Assert.True(IsBroken(new CrRequired { KeyLookup = null }, nameof(CrRequired.KeyLookup)));
        }

        [Fact]
        public void DateDefaultAndEmptyList_Broken()
        {
            Assert.True(IsBroken(new CrRequired { Date = default }, nameof(CrRequired.Date)));
            Assert.False(IsBroken(new CrRequired { Date = new DateTime(2026, 1, 1) }, nameof(CrRequired.Date)));
            Assert.True(IsBroken(new CrRequired { Items = new List<string>() }, nameof(CrRequired.Items)));
            Assert.False(IsBroken(new CrRequired { Items = new List<string> { "a" } }, nameof(CrRequired.Items)));
        }

        [Fact]
        public void KeyReferenceOnAnUnsupportedType_MetadataThrows()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => _context.Engine(typeof(CrBadKey)));

            Assert.Contains("Amount: [Required] is a key reference, but Decimal is not a key type", ex.Message);
        }
    }
}
