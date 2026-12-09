using System;
using System.Collections.Generic;
using System.Reflection;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    // the arguments and defaults of the rule attributes that compare a property with another one (the rules
    // themselves are tested through their rule methods)
    public class RuleAttributeArgumentTests
    {
        // the attribute, created for a reference property and a severity; its rule interface; its NullIsValid default
        public static IEnumerable<object[]> ReferenceRules() => new List<object[]>
        {
            new object[] { "GreaterThan", (Func<string, RuleSeverity, PropertyValidationAttribute>)
                ((r, s) => new GreaterThanAttribute(r, s)), typeof(IGreaterThanRule), true },
            new object[] { "LessThan", (Func<string, RuleSeverity, PropertyValidationAttribute>)
                ((r, s) => new LessThanAttribute(r, s)), typeof(ILessThanRule), true },
            new object[] { "EqualTo", (Func<string, RuleSeverity, PropertyValidationAttribute>)
                ((r, s) => new EqualToAttribute(r, s)), typeof(IEqualToRule), false },
            new object[] { "NotBothSet", (Func<string, RuleSeverity, PropertyValidationAttribute>)
                ((r, s) => new NotBothSetAttribute(r, s)), typeof(INotBothSetRule), true },
            new object[] { "AtLeastOneRequired", (Func<string, RuleSeverity, PropertyValidationAttribute>)
                ((r, s) => new AtLeastOneRequiredAttribute(r, s)), typeof(IAtLeastOneRequiredRule), false }
        };

        [Theory]
        [MemberData(nameof(ReferenceRules))]
        public void ReferenceProperty_NullEmptyOrBlank_Throws(string rule,
            Func<string, RuleSeverity, PropertyValidationAttribute> create, Type ruleType, bool nullIsValid)
        {
            Assert.Throws<ArgumentNullException>(() => create(null, RuleSeverity.Error));
            Assert.Throws<ArgumentNullException>(() => create(string.Empty, RuleSeverity.Error));
            Assert.Throws<ArgumentNullException>(() => create(" \t", RuleSeverity.Error));
        }

        [Theory]
        [MemberData(nameof(ReferenceRules))]
        public void Defaults_ReferenceTrimmed_RuleInterface_SeverityKept_NullIsValid_TwoDigits(string rule,
            Func<string, RuleSeverity, PropertyValidationAttribute> create, Type ruleType, bool nullIsValid)
        {
            var error = create(" Other ", RuleSeverity.Error);
            var warning = create("Other", RuleSeverity.Warning);

            Assert.Equal("Other", ((IRefPropertyRuleMetadata)error).ReferenceProperty);
            Assert.Equal(ruleType, error.RuleType);
            Assert.Equal(RuleSeverity.Error, error.Severity);
            Assert.Equal(RuleSeverity.Warning, warning.Severity);
            Assert.Equal(nullIsValid, error.NullIsValid);
            Assert.Equal(2, SignificantDigits(error).GetValue(error));
        }

        [Theory]
        [MemberData(nameof(ReferenceRules))]
        public void SignificantDigits_ZeroToFifteen_OthersThrow(string rule,
            Func<string, RuleSeverity, PropertyValidationAttribute> create, Type ruleType, bool nullIsValid)
        {
            var attribute = create("Other", RuleSeverity.Error);
            var property = SignificantDigits(attribute);

            property.SetValue(attribute, 0);
            var zero = property.GetValue(attribute);
            property.SetValue(attribute, 15);

            Assert.Equal(0, zero);
            Assert.Equal(15, property.GetValue(attribute));
            foreach (var invalid in new[] { -1, 16 })
            {
                var thrown = Assert.Throws<TargetInvocationException>(() => property.SetValue(attribute, invalid));
                Assert.IsType<ArgumentOutOfRangeException>(thrown.InnerException);
            }
            Assert.Equal(15, property.GetValue(attribute));
        }

        private static PropertyInfo SignificantDigits(PropertyValidationAttribute attribute)
            => attribute.GetType().GetProperty("SignificantDigits");

        [Fact]
        public void ExactLength_NotPositive_Throws_Defaults()
        {
            var attribute = new ExactLengthAttribute(3);

            Assert.Throws<ArgumentOutOfRangeException>(() => new ExactLengthAttribute(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ExactLengthAttribute(-2));
            Assert.Equal(3, attribute.LengthLimit);
            Assert.True(attribute.NullIsValid);
            Assert.Equal(RuleSeverity.Error, attribute.Severity);
            Assert.Equal(typeof(IExactLengthRule), attribute.RuleType);
            Assert.Equal(RuleSeverity.Warning, new ExactLengthAttribute(3, RuleSeverity.Warning).Severity);
        }

        [Fact]
        public void ExactLength_ApplyTo_NullBuilder_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new ExactLengthAttribute(3).ApplyTo(null));
        }

        [Fact]
        public void KeyReferenceAndNegativeOptions_DefaultOff()
        {
            var notBoth = new NotBothSetAttribute("Other");
            var atLeastOne = new AtLeastOneRequiredAttribute("Other");

            Assert.False(notBoth.IsKeyReference);
            Assert.False(atLeastOne.IsKeyReference);
            Assert.False(atLeastOne.AllowNegative);
        }
    }
}
