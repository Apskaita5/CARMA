using System;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;

namespace A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules
{
    // types that break one declaration convention each (DomainConventions.ValidateType), and correct ones

    public sealed class CvStringRuleOnInt { [MaxLength(5)] public int A { get; set; } }

    public sealed class CvDateSanityOnString { [DateSanity] public string A { get; set; } }

    public sealed class CvMaxFileSizeOnDecimal { [MaxFileSize(1)] public decimal A { get; set; } }

    public sealed class CvMinValueOnString { [MinValue(1)] public string A { get; set; } }

    public sealed class CvItemCountOnString { [ItemCount(1)] public string A { get; set; } }

    public sealed class CvSamePeriodOnInt
    {
        public int R { get; set; }
        [SamePeriod(nameof(R), DatePeriod.Day)] public int A { get; set; }
    }

    public sealed class CvGreaterThanOnBool
    {
        public bool R { get; set; }
        [GreaterThan(nameof(R))] public bool A { get; set; }
    }

    public sealed class CvReferenceTypeMismatch
    {
        public int R { get; set; }
        [LessThan(nameof(R))] public long A { get; set; }
    }

    public sealed class CvUnknownReference { [EqualTo("Nope")] public string A { get; set; } }

    public sealed class CvSelfReference { [NotBothSet(nameof(A))] public string A { get; set; } }

    public sealed class CvNationalIdWrongTypes
    {
        public int P { get; set; }
        public int C { get; set; }
        [NationalId(nameof(P), nameof(C))] public string A { get; set; }
    }

    public sealed class CvVatIdWrongCountry
    {
        public int C { get; set; }
        [VatId(CountryProperty = nameof(C))] public string A { get; set; }
    }

    public sealed class CvEnabledNotBool
    {
        public string Flag { get; set; }
        [MaxLength(5, EnabledProperty = nameof(Flag))] public string A { get; set; }
    }

    public sealed class CvAllowedValuesOnString { [VdRightsAllowed(Metadata.MdRights.Admin)] public string A { get; set; } }

    public sealed class CvGoodKeys
    {
        [Required(IsKeyReference = true)] public int? A { get; set; }
        [Required(IsKeyReference = true)] public Guid B { get; set; }
        [Required(IsKeyReference = true)] public CustomerLookup C { get; set; }
        [Required(IsKeyReference = true)] public DomainEntityIdentity<Customer> D { get; set; }
        [NotBothSet(nameof(A), IsKeyReference = true)] public ulong E { get; set; }
    }

    [PeriodOrder(EnabledProperty = "Nope")]
    public sealed class CvEntityEnabledUnknown { }

    [PeriodOrder(EnabledProperty = nameof(Count))]
    public sealed class CvEntityEnabledNotBool
    {
        public int Count { get; set; }
    }

    public class CvHiddenBase
    {
        public string Code { get; set; }
    }

    public class CvHidingMiddle : CvHiddenBase
    {
        public new string Code { get; set; }
    }

    /// <summary>
    /// Hides nothing itself: its middle class does.
    /// </summary>
    public sealed class CvHidingLeaf : CvHidingMiddle { }

    public interface ICvLevel0
    {
        string Code { get; }
    }

    public interface ICvLevel1 : ICvLevel0
    {
        new string Code { get; }
    }

    public interface ICvLevel2 : ICvLevel1
    {
        string Name { get; }
    }

    public class CvVirtualBase
    {
        public virtual string Name { get; set; }
    }

    public sealed class CvOverride : CvVirtualBase
    {
        public override string Name { get; set; }
    }

    /// <summary>
    /// A metadata relevant base class with a write-only property, and three types deriving from it.
    /// </summary>
    public class CvShapeBase : IDomainObject
    {
        private string _code;

        public string Code { set => _code = value; }
    }

    public sealed class CvShapeFirst : CvShapeBase { }

    public sealed class CvShapeSecond : CvShapeBase { }

    public sealed class CvShapeThird : CvShapeBase { }

    public sealed class CvRoundOrderOutOfRange { [DataKind(DataKind.Decimal, 30)] public decimal A { get; set; } }

    public sealed class CvRoundOrderNotApplicable { [DataKind(DataKind.Text, 2)] public string A { get; set; } }

    public sealed class CvLinesNotApplicable { [DataKind(DataKind.Text, Lines = 3)] public string A { get; set; } }

    public sealed class CvListColumnOutsideAList { [ListColumn(ListOperations.Sort)] public string A { get; set; } }

    public sealed class CvListColumnRow : QueryResultItemBase
    {
        [ListColumn(ListOperations.Sort)] public FileContent File { get; set; }

        [ListColumn(ListOperations.None, Summary = SummaryKind.Sum)] public string Name { get; set; }

        public override bool Match(string searchString) => false;
    }

    public sealed class CvDigitsMismatch
    {
        [DataKind(DataKind.Decimal, 4)]
        [MinValue(1, 2)]
        public decimal A { get; set; }
    }

    public sealed class CvForeignDisplay
    {
        [System.ComponentModel.DataAnnotations.Display(Name = "A")]
        public string A { get; set; }
    }

    public sealed class CvIgnoredWithMetadata
    {
        [IgnorePropertyMetadata]
        [ExcludeFromExport]
        public string A { get; set; }
    }

    public sealed class CvVisibleWhenItself
    {
        [VisibleWhen(nameof(A))] public bool A { get; set; }

        [VisibleWhen("Nope")] public string B { get; set; }
    }

    [LookupDisplay("A")]
    public sealed class CvLookupDisplayOnPlainType
    {
        public string A { get; set; }
    }

    [LookupDisplay("Name", "Code", "Code")]
    public sealed class CvLookupDisplayDuplicate : LookupBase<Customer>
    {
        public string Name { get; set; }

        public string Code { get; set; }

        public override bool Match(string searchString) => false;
    }

    [UseCaseDescription("ApproveUseCase")]
    public interface ICvUseCaseA { }

    [UseCaseDescription("ApproveUseCase")]
    public interface ICvUseCaseB { }

    public sealed class CvAmbiguousUseCase : ICvUseCaseA, ICvUseCaseB { }

    public sealed class CvCorrect
    {
        [Display("Invoice.Number")]
        [MaxLength(10)]
        public string Number { get; set; }

        [MinValue(0)]
        public decimal Amount { get; set; }
    }

    // ---- hidden methods

    public class CvMethodBase
    {
        public void Close() { }

        public virtual void Open() { }

        public void Find(string name) { }

        public T Convert<T>(T value) => value;

        public void Load(System.Collections.Generic.List<int> values) { }
    }

    /// <summary>
    /// Hides Close with new; Open overridden, Find overloaded, Convert with two type parameters: none hides.
    /// </summary>
    public sealed class CvMethodHider : CvMethodBase
    {
        public new void Close() { }

        public override void Open() { }

        public void Find(int id) { }

        public T Convert<T, TOther>(T value) => value;
    }

    public class CvMethodMiddle : CvMethodBase
    {
        public new void Load(System.Collections.Generic.List<int> values) { }
    }

    public sealed class CvMethodLeaf : CvMethodMiddle { }

    public sealed class CvGenericHider : CvMethodBase
    {
        public new TValue Convert<TValue>(TValue value) => value;
    }

    public sealed class CvFrameworkHider : DomainObject<CvFrameworkHider>
    {
        public CvFrameworkHider(IDomainContext context) : base(context) { }

        public new void Delete() { }
    }

    public sealed class CvObjectHider
    {
        public new string ToString() => "hidden";
    }

    public interface ICvMethods0
    {
        void Run();
    }

    public interface ICvMethods1 : ICvMethods0
    {
        new void Run();
    }

    // ---- related properties of property rules

    public sealed class CvRelatedProperties
    {
        public string Other { get; set; }

        [Required(RelatedProperties = new[] { nameof(Other), "Nope", nameof(Self) })]
        public string Self { get; set; }
    }
}
