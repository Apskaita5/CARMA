using System;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;

namespace A5Soft.CARMA.Domain.Tests.Fixtures.Metadata
{
    // the types the metadata cases read; texts are in TestResources

    /// <summary>
    /// A described class with every kind of property the metadata lists or skips.
    /// </summary>
    [ClassDescription("Invoice")]
    public sealed class MdInvoice
    {
        [Display("Invoice.Number", Order = 2)]
        public string Number { get; set; }

        [Display("Invoice.Date", Order = 1)]
        public DateTime Date { get; set; }

        public decimal Total { get; set; }

        public string CustomerName { get; set; }

        [IgnorePropertyMetadata]
        public string Hidden { get; set; }

        public static string StaticText { get; set; }

        internal string InternalText { get; set; }

        public string this[int index] => index.ToString();

        [MethodDescription("Invoice.Approve")]
        public void Approve() { }

        [MethodDescription("Invoice.Approve")]
        public void Approve(int level) { }

        [MethodDescription("Invoice.Missing")]
        public void Archive() { }

        public void NotDescribed() { }

        [MethodDescription("Invoice.Approve")]
        public static void StaticMethod() { }
    }

    /// <summary>
    /// No description: names split by camel case.
    /// </summary>
    public sealed class MdPlainOrderLine
    {
        public string ProductCode { get; set; }
    }

    [ClassDescription("Invoice")]
    public class MdDescribedBase
    {
        public string Code { get; set; }
    }

    /// <summary>
    /// [ClassDescription] is not inherited from a base class.
    /// </summary>
    public sealed class MdDerivedFromDescribed : MdDescribedBase { }

    [ClassDescription("Described")]
    public interface IMdDescribed : IDomainObject
    {
        string Code { get; }
    }

    /// <summary>
    /// Takes its description from a domain interface.
    /// </summary>
    public sealed class MdDescribedByInterface : IMdDescribed
    {
        public string Code { get; set; }
    }

    [ClassDescription("Described")]
    public interface IMdDescribedA : IDomainObject { }

    [ClassDescription("Invoice")]
    public interface IMdDescribedB : IDomainObject { }

    /// <summary>
    /// Inherits a description from two unrelated interfaces.
    /// </summary>
    public sealed class MdAmbiguousDescription : IMdDescribedA, IMdDescribedB { }

    public sealed class MdWriteOnly
    {
        private string _code;

        public string Code { set => _code = value; }
    }

    public class MdWriteOnlyBase
    {
        private string _code;

        public string Code { set => _code = value; }
    }

    public sealed class MdWriteOnlyDerived : MdWriteOnlyBase
    {
        public string Name { get; set; }
    }

    public class MdHiddenBase
    {
        public string Code { get; set; }
    }

    public sealed class MdHidingClass : MdHiddenBase
    {
        public new string Code { get; set; }
    }

    public interface IMdHiddenBase
    {
        string Code { get; }
    }

    public interface IMdHiding : IMdHiddenBase
    {
        new string Code { get; }
    }

    // ---- properties

    public interface IMdTitled
    {
        [Display("Named.Title")]
        string Title { get; }
    }

    /// <summary>
    /// [Display] from the interface only.
    /// </summary>
    public sealed class MdTitledByInterface : IMdTitled
    {
        public string Title { get; set; }
    }

    /// <summary>
    /// [Display] on the class and the interface: the class wins.
    /// </summary>
    public sealed class MdTitledOwn : IMdTitled
    {
        [Display("Override.Title")]
        public string Title { get; set; }
    }

    public class MdValueBase
    {
        public string BaseValue { get; set; } = "base";
    }

    /// <summary>
    /// Values, visibility, round orders, data kinds, export and widths.
    /// </summary>
    public sealed class MdValues : MdValueBase
    {
        public int Count { get; set; }

        public bool ShowNote { get; set; }

        [VisibleWhen(nameof(ShowNote))]
        public string Note { get; set; }

        [VisibleWhen(nameof(ShowNote), Inversed = true)]
        public string Placeholder { get; set; }

        public decimal Price { get; set; }

        [DataKind(DataKind.Decimal, 4)]
        public decimal Rate { get; set; }

        [DataKind(DataKind.MultilineText, Lines = 5)]
        public string Comment { get; set; }

        [ExcludeFromExport]
        public string Secret { get; set; }

        public MdColor Color { get; set; }

        [Display("Nullable.Amount")]
        public decimal? Amount { get; set; }

        [Display("Nullable.Amount")]
        public decimal Required { get; set; }
    }

    public sealed class MdBadDataKind
    {
        [DataKind(DataKind.Email)]
        public int Count { get; set; }
    }

    public sealed class MdBadVisibleWhen
    {
        [VisibleWhen("Count")]
        public string Note { get; set; }

        public int Count { get; set; }
    }

    /// <summary>
    /// A list item with list columns.
    /// </summary>
    public sealed class MdReportRow : QueryResultItemBase
    {
        [ListColumn(ListOperations.Sort | ListOperations.Filter, Summary = SummaryKind.Sum)]
        public decimal Amount { get; set; }

        [ListColumn(ListOperations.All)]
        public string Name { get; set; }

        public override bool Match(string searchString) => searchString.IsFoundInAny(Name);
    }

    // ---- methods

    public class MdMethodBase
    {
        [MethodDescription("Invoice.Approve")]
        public virtual void Approve() { }

        [MethodDescription("Invoice.Approve")]
        public virtual void Reject() { }

        [MethodDescription("Invoice.Approve")]
        public void Close() { }
    }

    public class MdMethodMiddle : MdMethodBase
    {
        public override void Approve() { }
    }

    /// <summary>
    /// Approve: inherited through two overrides; Reject: an override with its own description.
    /// </summary>
    public sealed class MdMethodLeaf : MdMethodMiddle
    {
        public override void Approve() { }

        [MethodDescription("Method.Reject")]
        public override void Reject() { }
    }

    /// <summary>
    /// Hides a described method with new.
    /// </summary>
    public sealed class MdMethodHider : MdMethodBase
    {
        public new void Close() { }
    }

    // ---- enums

    public enum MdColor
    {
        [Display("Color.Red")]
        Red = 1,

        [Display("Color.Green", Order = 1)]
        Green = 2,

        [Display("Color.NoText")]
        Blue = 3
    }

    [Flags]
    public enum MdRights
    {
        None = 0,

        [Display("Rights.Read")]
        Read = 1,

        [Display("Rights.Write")]
        Write = 2,

        Admin = 4
    }

    [Flags]
    public enum MdBits
    {
        A = 1,
        B = 2
    }

    [Flags]
    public enum MdOtherBits
    {
        X = 1
    }

    public enum MdBig : ulong
    {
        Low = 1,
        Top = 0x8000000000000000
    }

    [Flags]
    public enum MdBigFlags : ulong
    {
        Low = 1,
        Top = 0x8000000000000000
    }

    /// <summary>
    /// Bit 2 is only in a combined value.
    /// </summary>
    [Flags]
    public enum MdBadFlags
    {
        A = 1,
        AB = 3
    }

    // ---- interfaces, use cases, lookups

    public interface IMdBaseEntity
    {
        string Inherited { get; }
    }

    public interface IMdChildEntity : IMdBaseEntity
    {
        string Own { get; }
    }

    [UseCaseDescription("ApproveUseCase")]
    public interface IMdApproveUseCase { }

    public interface IMdUndescribedUseCase { }

    [LookupDisplay(nameof(Name), nameof(Code), nameof(Name))]
    public sealed class MdCustomerLookup : LookupBase<Customer>
    {
        public MdCustomerLookup(string id, string code, string name)
        {
            Id = id;
            Code = code;
            Name = name;
        }

        public string Code { get; }

        public string Name { get; }

        public MdColor Color { get; set; } = MdColor.Green;

        public override bool Match(string searchString) => searchString.IsFoundInAny(Code, Name);
    }

    [LookupDisplay(nameof(Color))]
    public sealed class MdColorLookup : LookupBase<Customer>
    {
        public MdColorLookup(string id, MdColor color)
        {
            Id = id;
            Color = color;
        }

        public MdColor Color { get; }

        public override bool Match(string searchString) => false;
    }

    [LookupDisplay("Title")]
    public sealed class MdBadLookup : LookupBase<Customer>
    {
        public string Name { get; set; }

        public override bool Match(string searchString) => false;
    }

    public sealed class MdPlainLookup : LookupBase<Customer>
    {
        public MdPlainLookup(string id) => Id = id;

        public override bool Match(string searchString) => false;

        public override string ToString() => "lookup " + Id.Key;
    }

    /// <summary>
    /// A property of each type the data kind is inferred from.
    /// </summary>
    public sealed class MdKinds
    {
        public FileContent File { get; set; }
    }
}
