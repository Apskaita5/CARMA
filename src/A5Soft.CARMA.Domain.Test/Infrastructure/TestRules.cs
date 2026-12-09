using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    // the rule implementations an app supplies, with fixed messages the tests assert: "<Rule>:<arguments>" (the first
    // four keep the messages the older cases assert); ReturnBlank makes a message method return a blank message

    public sealed class TestRequiredRule : RequiredRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName)
            => ReturnBlank ? " " : $"{localizedPropName} required";
    }

    public sealed class TestMinValueRule : MinValueRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string minValue)
            => ReturnBlank ? " " : $"{localizedPropName} min {minValue}";
    }

    public sealed class TestMaxValueRule : MaxValueRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string maxValue)
            => ReturnBlank ? " " : $"{localizedPropName} max {maxValue}";
    }

    public sealed class TestGreaterThanRule : GreaterThanRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string localizedOtherPropName)
            => ReturnBlank ? " " : $"{localizedPropName} > {localizedOtherPropName}";
    }

    public sealed class TestLessThanRule : LessThanRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string localizedOtherPropName)
            => ReturnBlank ? " " : $"LessThan:{localizedPropName}:{localizedOtherPropName}";
    }

    public sealed class TestEqualToRule : EqualToRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string localizedOtherPropName)
            => ReturnBlank ? " " : $"EqualTo:{localizedPropName}:{localizedOtherPropName}";
    }

    public sealed class TestMaxLengthRule : MaxLengthRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, int maxLength)
            => ReturnBlank ? " " : $"MaxLength:{localizedPropName}:{maxLength}";
    }

    public sealed class TestMinLengthRule : MinLengthRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, int minLength)
            => ReturnBlank ? " " : $"MinLength:{localizedPropName}:{minLength}";
    }

    public sealed class TestExactLengthRule : ExactLengthRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName)
            => ReturnBlank ? " " : $"ExactLength:{localizedPropName}";
    }

    public sealed class TestAtLeastOneRequiredRule : AtLeastOneRequiredRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string localizedOtherPropName)
            => ReturnBlank ? " " : $"AtLeastOneRequired:{localizedPropName}:{localizedOtherPropName}";
    }

    public sealed class TestNotBothSetRule : NotBothSetRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string localizedOtherPropName)
            => ReturnBlank ? " " : $"NotBothSet:{localizedPropName}:{localizedOtherPropName}";
    }

    public sealed class TestItemCountRule : ItemCountRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetTooFewLocalizedErrorMessageFor(string localizedPropName, int minCount)
            => ReturnBlank ? " " : $"ItemCount.TooFew:{localizedPropName}:{minCount}";

        protected override string GetTooManyLocalizedErrorMessageFor(string localizedPropName, int maxCount)
            => ReturnBlank ? " " : $"ItemCount.TooMany:{localizedPropName}:{maxCount}";
    }

    public sealed class TestDateSanityRule : DateSanityRuleBase
    {
        public TestDateSanityRule(IClock clock) : base(clock) { }

        public bool ReturnBlank { get; set; }

        protected override string GetTooOldLocalizedErrorMessageFor(string localizedPropName)
            => ReturnBlank ? " " : $"DateSanity.TooOld:{localizedPropName}";

        protected override string GetInFutureLocalizedErrorMessageFor(string localizedPropName)
            => ReturnBlank ? " " : $"DateSanity.InFuture:{localizedPropName}";
    }

    /// <summary>
    /// The fiscal year and the first day of the week are the tenant's: set here per test.
    /// </summary>
    public sealed class TestSamePeriodRule : SamePeriodRuleBase
    {
        public TestSamePeriodRule(IClock clock) : base(clock) { }

        public bool ReturnBlank { get; set; }

        public int FirstMonthOfYear { get; set; } = 1;

        public DayOfWeek FirstDayOfWeek { get; set; } = DayOfWeek.Monday;

        protected override int GetFirstMonthOfYear(object instance, IEntityMetadata entityMetadata) => FirstMonthOfYear;

        protected override DayOfWeek GetFirstDayOfWeek(object instance, IEntityMetadata entityMetadata) => FirstDayOfWeek;

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string localizedOtherPropName,
            DatePeriod period)
            => ReturnBlank ? " " : $"SamePeriod:{localizedPropName}:{localizedOtherPropName}:{period}";
    }

    public sealed class TestEmailAddressRule : EmailAddressRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName)
            => ReturnBlank ? " " : $"EmailAddress:{localizedPropName}";
    }

    public sealed class TestUrlRule : UrlRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName)
            => ReturnBlank ? " " : $"Url:{localizedPropName}";
    }

    public sealed class TestIbanRule : IbanRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName)
            => ReturnBlank ? " " : $"Iban:{localizedPropName}";

        protected override string GetCountryNotAllowedLocalizedErrorMessageFor(string localizedPropName,
            string countryCode)
            => ReturnBlank ? " " : $"Iban.Country:{localizedPropName}:{countryCode}";
    }

    public sealed class TestPhoneNumberRule : PhoneNumberRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName)
            => ReturnBlank ? " " : $"PhoneNumber:{localizedPropName}";
    }

    /// <summary>
    /// A national id is valid when it starts with "OK"; every call is recorded as "value|isPerson|country".
    /// </summary>
    public sealed class TestNationalIdRule : NationalIdRuleBase
    {
        public bool ReturnBlank { get; set; }

        public List<string> Calls { get; } = new List<string>();

        protected override bool IsValidNationalId(string value, bool isNaturalPerson, string countryCode)
        {
            Calls.Add($"{value}|{isNaturalPerson}|{countryCode}");
            return value.StartsWith("OK", StringComparison.Ordinal);
        }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, bool isNaturalPerson,
            string countryCode)
            => ReturnBlank ? " " : $"NationalId:{localizedPropName}:{isNaturalPerson}:{countryCode}";
    }

    /// <summary>
    /// A VAT id is valid when it starts with "OK"; every call is recorded as "value|country".
    /// </summary>
    public sealed class TestVatIdRule : VatIdRuleBase
    {
        public bool ReturnBlank { get; set; }

        public List<string> Calls { get; } = new List<string>();

        protected override bool IsValidVatId(string value, string countryCode)
        {
            Calls.Add($"{value}|{countryCode}");
            return value.StartsWith("OK", StringComparison.Ordinal);
        }

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string countryCode)
            => ReturnBlank ? " " : $"VatId:{localizedPropName}:{countryCode}";
    }

    public sealed class TestFileExtensionRule : FileExtensionRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(string extension, string validExtensions)
            => ReturnBlank ? " " : $"FileExtension:{extension}:{validExtensions}";
    }

    public sealed class TestMaxFileSizeRule : MaxFileSizeRuleBase
    {
        public bool ReturnBlank { get; set; }

        protected override string GetLocalizedErrorMessageFor(decimal actualSizeMB, int maxSizeMB)
            => ReturnBlank ? " " : $"MaxFileSize:{actualSizeMB.ToString(System.Globalization.CultureInfo.InvariantCulture)}:{maxSizeMB}";
    }
}
