using System;
using System.Collections.Generic;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules;

namespace A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules
{
    // POCOs carrying the common rules: each case sets one property and validates it

    public sealed class CrRequired
    {
        [Required] public string Text { get; set; }
        [Required(AllowEmptyStrings = true)] public string AllowEmpty { get; set; }
        [Required] public int Count { get; set; }
        [Required(AllowNegative = true)] public int Signed { get; set; }
        [Required] public decimal Amount { get; set; }
        [Required(SignificantDigits = 3)] public decimal Precise { get; set; }
        [Required] public double Ratio { get; set; }
        [Required] public Guid Plain { get; set; }
        [Required(IsKeyReference = true)] public Guid KeyGuid { get; set; }
        [Required(IsKeyReference = true)] public string KeyText { get; set; }
        [Required(IsKeyReference = true)] public int? KeyInt { get; set; }
        [Required(IsKeyReference = true)] public long KeyLong { get; set; }
        [Required(IsKeyReference = true)] public ulong KeyULong { get; set; }
        [Required(IsKeyReference = true)] public CustomerLookup KeyLookup { get; set; }
        [Required] public DateTime Date { get; set; }
        [Required] public List<string> Items { get; set; }
    }

    public sealed class CrBadKey
    {
        [Required(IsKeyReference = true)] public decimal Amount { get; set; }
    }

    public sealed class CrLength
    {
        [MaxLength(5)] public string Max { get; set; }
        [MinLength(3)] public string Min { get; set; }
        [ExactLength(4)] public string Exact { get; set; }
    }

    public sealed class CrRange
    {
        [MinValue(10)] [MaxValue(20)] public int Int { get; set; }
        [MinValue(10)] [MaxValue(20)] public long Long { get; set; }
        [MinValue(10)] [MaxValue(20)] public decimal Decimal { get; set; }
        [MinValue(10)] [MaxValue(20)] public double Double { get; set; }
        [MinValue(10.005, 2)] public decimal Rounded { get; set; }
        [MinValue(0.5)] [MaxValue(10.5)] public int Fractional { get; set; }
        [MinValue(10)] public int? Nullable { get; set; }
        [MaxValue(1000000)] public decimal Big { get; set; }
    }

    /// <summary>
    /// A greater than rule that does not take null as valid: a null number reads 0, a null date compares to nothing.
    /// </summary>
    public sealed class StrictGreaterThanAttribute : GreaterThanAttribute
    {
        public StrictGreaterThanAttribute(string referenceProperty) : base(referenceProperty)
        {
            NullIsValid = false;
        }
    }

    public sealed class CrCompare
    {
        public int IntRef { get; set; }
        [GreaterThan(nameof(IntRef))] public int IntGt { get; set; }
        [LessThan(nameof(IntRef))] public int IntLt { get; set; }
        [GreaterThan(nameof(IntRef), EqualValuesAreValid = true)] public int IntGe { get; set; }

        public decimal DecRef { get; set; }
        [GreaterThan(nameof(DecRef))] public decimal DecGt { get; set; }

        public DateTime DateRef { get; set; }
        [GreaterThan(nameof(DateRef))] public DateTime DateGt { get; set; }
        [GreaterThan(nameof(DateRef), EvaluateTime = true)] public DateTime TimeGt { get; set; }

        public DateTimeOffset OffsetRef { get; set; }
        [LessThan(nameof(OffsetRef), EvaluateTime = true)] public DateTimeOffset OffsetLt { get; set; }

        public DateTime? NullDateRef { get; set; }
        [GreaterThan(nameof(NullDateRef))] public DateTime? NullDateGt { get; set; }
        [StrictGreaterThan(nameof(NullDateRef))] public DateTime? StrictDateGt { get; set; }

        public int? NullIntRef { get; set; }
        [StrictGreaterThan(nameof(NullIntRef))] public int? StrictIntGt { get; set; }

        public double DoubleRef { get; set; }
        [GreaterThan(nameof(DoubleRef))] public double DoubleGt { get; set; }
    }

    public sealed class CrEqual
    {
        public string TextRef { get; set; }
        [EqualTo(nameof(TextRef))] public string Text { get; set; }
        [EqualTo(nameof(TextRef), StringComparison = StringComparison.OrdinalIgnoreCase)] public string TextIgnoreCase { get; set; }

        public decimal? NumberRef { get; set; }
        [EqualTo(nameof(NumberRef))] public decimal? Number { get; set; }

        public DateTime? DateRef { get; set; }
        [EqualTo(nameof(DateRef))] public DateTime? Date { get; set; }

        public double DoubleRef { get; set; }
        [EqualTo(nameof(DoubleRef))] public double Double { get; set; }
    }

    public sealed class CrPairs
    {
        public string Phone { get; set; }
        [AtLeastOneRequired(nameof(Phone))] public string Email { get; set; }

        public int? OtherKey { get; set; }
        [AtLeastOneRequired(nameof(OtherKey), IsKeyReference = true)] public int? Key { get; set; }

        public decimal Debit { get; set; }
        [NotBothSet(nameof(Debit))] public decimal Credit { get; set; }

        public Guid PlainRef { get; set; }
        [NotBothSet(nameof(PlainRef))] public Guid Plain { get; set; }
    }

    public sealed class CrItems
    {
        [ItemCount(1, 2)] public DomainBindingList<OrderLine> Items { get; set; }
    }

    public sealed class CrDates
    {
        [DateSanity] public DateTime Date { get; set; }
        [DateSanity(MaxAgeYears = 1)] public DateTime? Recent { get; set; }
    }

    public sealed class CrPeriods
    {
        public DateTime Ref { get; set; }
        [SamePeriod(nameof(Ref), DatePeriod.Day)] public DateTime Day { get; set; }
        [SamePeriod(nameof(Ref), DatePeriod.Week)] public DateTime Week { get; set; }
        [SamePeriod(nameof(Ref), DatePeriod.Month)] public DateTime Month { get; set; }
        [SamePeriod(nameof(Ref), DatePeriod.Quarter)] public DateTime Quarter { get; set; }
        [SamePeriod(nameof(Ref), DatePeriod.HalfYear)] public DateTime HalfYear { get; set; }
        [SamePeriod(nameof(Ref), DatePeriod.Year)] public DateTime Year { get; set; }

        public DateTimeOffset? OffsetRef { get; set; }
        [SamePeriod(nameof(OffsetRef), DatePeriod.Day)] public DateTimeOffset? OffsetDay { get; set; }
    }

    public sealed class CrFormats
    {
        [EmailAddress] public string Email { get; set; }
        [EmailAddress(AllowMultipleAddresses = true)] public string Emails { get; set; }
        [Url] public string Url { get; set; }
        [Iban] public string Iban { get; set; }
        [Iban(AllowedCountries = new[] { "gb", " LT " })] public string LocalIban { get; set; }
        [PhoneNumber] public string Phone { get; set; }
        [PhoneNumber(AllowMultiple = true)] public string Phones { get; set; }
    }

    public sealed class CrIds
    {
        public bool IsPerson { get; set; }
        public bool? MaybePerson { get; set; }
        public string Country { get; set; }

        [NationalId(nameof(IsPerson), nameof(Country))] public string PersonId { get; set; }
        [NationalId(nameof(IsPerson), nameof(Country), PersonPropertyInversed = true)] public string CompanyId { get; set; }
        [NationalId(nameof(MaybePerson), nameof(Country))] public string MaybeId { get; set; }

        [VatId(CountryProperty = nameof(Country))] public string Vat { get; set; }
        [VatId] public string VatWithoutCountry { get; set; }
    }

    public sealed class CrFiles
    {
        [FileExtension(FileType.Pdf, FileType.GZip)] public string Extension { get; set; }
        [MaxFileSize(2)] public long Size { get; set; }
        [MaxFileSize(1, RuleSeverity.Warning)] public int? SmallSize { get; set; }
    }

    /// <summary>
    /// The value types the value helpers handle beyond the common ones.
    /// </summary>
    public sealed class CrValueTypes
    {
        [Required] public uint UInt { get; set; }
        [Required] public ushort UShort { get; set; }
        [Required] public byte Byte { get; set; }
        [Required] public sbyte SByte { get; set; }
        [Required(AllowNegative = true)] public short Short { get; set; }
        [Required] public float Float { get; set; }
        [MinValue(0.1, 2)] public decimal Tenth { get; set; }
        [MaxValue(1.5)] public float FloatMax { get; set; }
        [MaxValue(1e20)] public ulong Huge { get; set; }
        public long LongRef { get; set; }
        [GreaterThan(nameof(LongRef))] public long LongGt { get; set; }
        public Guid GuidRef { get; set; }
        [EqualTo(nameof(GuidRef))] public Guid GuidEq { get; set; }
        [Required(IsKeyReference = true)] public ushort? SmallKey { get; set; }
    }

    public sealed class CrMixedTypes
    {
        public long Reference { get; set; }
        [GreaterThan(nameof(Reference))] public int Value { get; set; }
    }

    public sealed class CrKeyOnDate
    {
        [AtLeastOneRequired(nameof(Other), IsKeyReference = true)] public DateTime Date { get; set; }
        public DateTime Other { get; set; }
    }
}
