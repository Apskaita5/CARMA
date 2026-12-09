using System;
using System.Collections.Generic;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    // a message method returning a blank message throws, naming the rule, the method and the culture (a blank message
    // would let the value pass); the same broken value with a real message is reported
    [Collection("Culture")]
    public class BlankMessageTests
    {
        private sealed class Case
        {
            public Case(Type ruleInterface, Func<IClock, IValidationRule> rule, Func<DomainTestContext, object> poco, string property,
                string method)
            {
                RuleInterface = ruleInterface;
                Rule = rule;
                Poco = poco;
                Property = property;
                Method = method;
            }

            public Type RuleInterface { get; }
            public Func<IClock, IValidationRule> Rule { get; }
            public Func<DomainTestContext, object> Poco { get; }
            public string Property { get; }
            public string Method { get; }
        }

        private const string Message = "GetLocalizedErrorMessageFor";

        private static readonly Dictionary<string, Case> Cases = new Dictionary<string, Case>
        {
            ["Required"] = new Case(typeof(IRequiredRule), c => new TestRequiredRule { ReturnBlank = true },
                c => new CrRequired(), nameof(CrRequired.Text), Message),
            ["MinValue"] = new Case(typeof(IMinValueRule), c => new TestMinValueRule { ReturnBlank = true },
                c => new CrRange { Int = 1 }, nameof(CrRange.Int), Message),
            ["MaxValue"] = new Case(typeof(IMaxValueRule), c => new TestMaxValueRule { ReturnBlank = true },
                c => new CrRange { Int = 99 }, nameof(CrRange.Int), Message),
            ["GreaterThan"] = new Case(typeof(IGreaterThanRule), c => new TestGreaterThanRule { ReturnBlank = true },
                c => new CrCompare(), nameof(CrCompare.IntGt), Message),
            ["LessThan"] = new Case(typeof(ILessThanRule), c => new TestLessThanRule { ReturnBlank = true },
                c => new CrCompare(), nameof(CrCompare.IntLt), Message),
            ["EqualTo"] = new Case(typeof(IEqualToRule), c => new TestEqualToRule { ReturnBlank = true },
                c => new CrEqual { Text = "a", TextRef = "b" }, nameof(CrEqual.Text), Message),
            ["MaxLength"] = new Case(typeof(IMaxLengthRule), c => new TestMaxLengthRule { ReturnBlank = true },
                c => new CrLength { Max = "toolong" }, nameof(CrLength.Max), Message),
            ["MinLength"] = new Case(typeof(IMinLengthRule), c => new TestMinLengthRule { ReturnBlank = true },
                c => new CrLength { Min = "a" }, nameof(CrLength.Min), Message),
            ["ExactLength"] = new Case(typeof(IExactLengthRule), c => new TestExactLengthRule { ReturnBlank = true },
                c => new CrLength { Exact = "a" }, nameof(CrLength.Exact), Message),
            ["AtLeastOneRequired"] = new Case(typeof(IAtLeastOneRequiredRule), c => new TestAtLeastOneRequiredRule { ReturnBlank = true },
                c => new CrPairs(), nameof(CrPairs.Email), Message),
            ["NotBothSet"] = new Case(typeof(INotBothSetRule), c => new TestNotBothSetRule { ReturnBlank = true },
                c => new CrPairs { Credit = 1, Debit = 1 }, nameof(CrPairs.Credit), Message),
            ["ItemCount.TooFew"] = new Case(typeof(IItemCountRule), c => new TestItemCountRule { ReturnBlank = true },
                c => new CrItems(), nameof(CrItems.Items), "GetTooFewLocalizedErrorMessageFor"),
            ["ItemCount.TooMany"] = new Case(typeof(IItemCountRule), c => new TestItemCountRule { ReturnBlank = true },
                c => new CrItems { Items = Lines(c, 3) }, nameof(CrItems.Items), "GetTooManyLocalizedErrorMessageFor"),
            ["DateSanity.InFuture"] = new Case(typeof(IDateSanityRule), c => new TestDateSanityRule(c) { ReturnBlank = true },
                c => new CrDates { Date = new DateTime(2030, 1, 1) }, nameof(CrDates.Date), "GetInFutureLocalizedErrorMessageFor"),
            ["DateSanity.TooOld"] = new Case(typeof(IDateSanityRule), c => new TestDateSanityRule(c) { ReturnBlank = true },
                c => new CrDates { Date = new DateTime(1990, 1, 1) }, nameof(CrDates.Date), "GetTooOldLocalizedErrorMessageFor"),
            ["SamePeriod"] = new Case(typeof(ISamePeriodRule), c => new TestSamePeriodRule(c) { ReturnBlank = true },
                c => new CrPeriods { Ref = new DateTime(2026, 1, 1), Day = new DateTime(2026, 1, 2) }, nameof(CrPeriods.Day), Message),
            ["EmailAddress"] = new Case(typeof(IEmailAddressRule), c => new TestEmailAddressRule { ReturnBlank = true },
                c => new CrFormats { Email = "bad" }, nameof(CrFormats.Email), Message),
            ["Url"] = new Case(typeof(IUrlRule), c => new TestUrlRule { ReturnBlank = true },
                c => new CrFormats { Url = "bad" }, nameof(CrFormats.Url), Message),
            ["Iban"] = new Case(typeof(IIbanRule), c => new TestIbanRule { ReturnBlank = true },
                c => new CrFormats { Iban = "bad" }, nameof(CrFormats.Iban), Message),
            ["Iban.Country"] = new Case(typeof(IIbanRule), c => new TestIbanRule { ReturnBlank = true },
                c => new CrFormats { LocalIban = "DE89370400440532013000" }, nameof(CrFormats.LocalIban),
                "GetCountryNotAllowedLocalizedErrorMessageFor"),
            ["PhoneNumber"] = new Case(typeof(IPhoneNumberRule), c => new TestPhoneNumberRule { ReturnBlank = true },
                c => new CrFormats { Phone = "bad" }, nameof(CrFormats.Phone), Message),
            ["NationalId"] = new Case(typeof(INationalIdRule), c => new TestNationalIdRule { ReturnBlank = true },
                c => new CrIds { PersonId = "BAD" }, nameof(CrIds.PersonId), Message),
            ["VatId"] = new Case(typeof(IVatIdRule), c => new TestVatIdRule { ReturnBlank = true },
                c => new CrIds { Vat = "BAD" }, nameof(CrIds.Vat), Message),
            ["FileExtension"] = new Case(typeof(IFileExtensionRule), c => new TestFileExtensionRule { ReturnBlank = true },
                c => new CrFiles { Extension = "doc" }, nameof(CrFiles.Extension), Message),
            ["MaxFileSize"] = new Case(typeof(IMaxFileSizeRule), c => new TestMaxFileSizeRule { ReturnBlank = true },
                c => new CrFiles { Size = long.MaxValue / 2 }, nameof(CrFiles.Size), Message),
            ["AllowedValues"] = new Case(typeof(IVdRightsAllowedRule), c => new BlankRightsAllowedRule(),
                c => new VdConstraints { Rights = MdRights.Admin }, nameof(VdConstraints.Rights), Message)
        };

        public static IEnumerable<object[]> CaseNames()
        {
            foreach (var name in Cases.Keys) yield return new object[] { name };
        }

        [Theory]
        [MemberData(nameof(CaseNames))]
        public void BlankMessage_Throws_NamingRuleMethodAndCulture(string caseName)
        {
            var testCase = Cases[caseName];
            var context = new DomainTestContext();
            var rule = testCase.Rule(context.Clock);
            Register(context, testCase.RuleInterface, rule);
            if (caseName == "AllowedValues") context.WithRule<IVdCustomerAllowedRule>(new VdCustomerAllowedRule());

            InvalidOperationException ex;
            using (new CultureScope("lt-LT"))
                ex = Assert.Throws<InvalidOperationException>(() => context.Broken(testCase.Poco(context), testCase.Property));

            Assert.Contains($"Rule {rule.GetType().FullName}.{testCase.Method} returned a blank message for culture 'lt-LT'",
                ex.Message);
        }

        [Fact]
        public void RealMessage_ReturnedUnchanged()
        {
            Assert.Equal("Text required", new DomainTestContext().Message(new CrRequired(), nameof(CrRequired.Text)));
        }

        private static DomainBindingList<OrderLine> Lines(DomainTestContext context, int count)
        {
            var result = new DomainBindingList<OrderLine>(context);
            for (var i = 0; i < count; i++) result.Add(TestData.NewLine(context));
            return result;
        }

        private static void Register(DomainTestContext context, Type ruleInterface, IValidationRule rule)
        {
            typeof(DomainTestContext).GetMethod(nameof(DomainTestContext.WithRule)).MakeGenericMethod(ruleInterface)
                .Invoke(context, new object[] { rule });
        }

        private sealed class BlankRightsAllowedRule : EnumAllowedValuesRuleBase<MdRights, VdRightsAllowedAttribute>,
            IVdRightsAllowedRule
        {
            protected override bool IsAllowed(object instance, MdRights candidate, VdRightsAllowedAttribute metadata)
                => (candidate & metadata.Disallowed) == 0;

            protected override string GetLocalizedErrorMessageFor(string localizedPropName, string candidateDescription)
                => string.Empty;
        }
    }
}
