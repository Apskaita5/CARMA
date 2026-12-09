using System;
using System.Linq;
using System.ComponentModel;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// A property for every value setter overload of <see cref="DomainObject{T}"/>, each with a counting rule
    /// (<see cref="CountingAttribute"/>), and every property locked while <see cref="LockAll"/> is set: for the cases
    /// that check each setter for the same outcomes.
    /// </summary>
    public sealed class EverySetter : DomainObject<EverySetter>
    {
        private string _text; private string _singleLine; private string _multiLine;
        private char _char; private char? _charN;
        private Guid _guid; private Guid? _guidN;
        private int _int; private int? _intN;
        private uint _uint; private uint? _uintN;
        private short _short; private short? _shortN;
        private ushort _ushort; private ushort? _ushortN;
        private byte _byte; private byte? _byteN;
        private sbyte _sbyte; private sbyte? _sbyteN;
        private long _long; private long? _longN;
        private ulong _ulong; private ulong? _ulongN;
        private decimal _decimal; private decimal? _decimalN;
        private double _double; private double? _doubleN;
        private float _float; private float? _floatN;
        private DateTime _date; private DateTime? _dateN;
        private DateTimeOffset _moment; private DateTimeOffset? _momentN;
        private TimeSpan _span; private TimeSpan? _spanN;
        private bool _bool; private bool? _boolN;
        private Status _status; private Status? _statusN;
        private CustomerLookup _customer;
        private DomainEntityIdentity<Customer> _customerId;
        private Disposable _resource;
        [ChildField(nameof(Kid))]
        private OrderLine _kid;

        public EverySetter(IDomainContext context) : base(context)
        {
            RegisterCurrentChildValues();
        }

        [Browsable(false)]
        [IgnorePropertyMetadata]
        public bool LockAll { get; set; }

        public override string[] LockedProperties => LockAll
            ? RulesManagerPropertyNames()
            : base.LockedProperties;

        [Counting] public string Text { get => _text; set => LastResult = SetPropertyValue(ref _text, value); }
        [Counting] public string SingleLine { get => _singleLine; set => LastResult = SetPropertyValue(ref _singleLine, value, TextSanitizing.SingleLine); }
        [Counting] public string MultiLine { get => _multiLine; set => LastResult = SetPropertyValue(ref _multiLine, value, TextSanitizing.MultiLine); }
        [Counting] public char Char { get => _char; set => LastResult = SetPropertyValue(ref _char, value); }
        [Counting] public char? CharN { get => _charN; set => LastResult = SetPropertyValue(ref _charN, value); }
        [Counting] public Guid Guid { get => _guid; set => LastResult = SetPropertyValue(ref _guid, value); }
        [Counting] public Guid? GuidN { get => _guidN; set => LastResult = SetPropertyValue(ref _guidN, value); }
        [Counting] public int Int { get => _int; set => LastResult = SetPropertyValue(ref _int, value); }
        [Counting] public int? IntN { get => _intN; set => LastResult = SetPropertyValue(ref _intN, value); }
        [Counting] public uint UInt { get => _uint; set => LastResult = SetPropertyValue(ref _uint, value); }
        [Counting] public uint? UIntN { get => _uintN; set => LastResult = SetPropertyValue(ref _uintN, value); }
        [Counting] public short Short { get => _short; set => LastResult = SetPropertyValue(ref _short, value); }
        [Counting] public short? ShortN { get => _shortN; set => LastResult = SetPropertyValue(ref _shortN, value); }
        [Counting] public ushort UShort { get => _ushort; set => LastResult = SetPropertyValue(ref _ushort, value); }
        [Counting] public ushort? UShortN { get => _ushortN; set => LastResult = SetPropertyValue(ref _ushortN, value); }
        [Counting] public byte Byte { get => _byte; set => LastResult = SetPropertyValue(ref _byte, value); }
        [Counting] public byte? ByteN { get => _byteN; set => LastResult = SetPropertyValue(ref _byteN, value); }
        [Counting] public sbyte SByte { get => _sbyte; set => LastResult = SetPropertyValue(ref _sbyte, value); }
        [Counting] public sbyte? SByteN { get => _sbyteN; set => LastResult = SetPropertyValue(ref _sbyteN, value); }
        [Counting] public long Long { get => _long; set => LastResult = SetPropertyValue(ref _long, value); }
        [Counting] public long? LongN { get => _longN; set => LastResult = SetPropertyValue(ref _longN, value); }
        [Counting] public ulong ULong { get => _ulong; set => LastResult = SetPropertyValue(ref _ulong, value); }
        [Counting] public ulong? ULongN { get => _ulongN; set => LastResult = SetPropertyValue(ref _ulongN, value); }
        [Counting] public decimal Decimal { get => _decimal; set => LastResult = SetPropertyValue(ref _decimal, value, 2); }
        [Counting] public decimal? DecimalN { get => _decimalN; set => LastResult = SetPropertyValue(ref _decimalN, value, 2); }
        [Counting] public double Double { get => _double; set => LastResult = SetPropertyValue(ref _double, value, 2); }
        [Counting] public double? DoubleN { get => _doubleN; set => LastResult = SetPropertyValue(ref _doubleN, value, 2); }
        [Counting] public float Float { get => _float; set => LastResult = SetPropertyValue(ref _float, value, 2); }
        [Counting] public float? FloatN { get => _floatN; set => LastResult = SetPropertyValue(ref _floatN, value, 2); }
        [Counting] public DateTime Date { get => _date; set => LastResult = SetPropertyValue(ref _date, value); }
        [Counting] public DateTime? DateN { get => _dateN; set => LastResult = SetPropertyValue(ref _dateN, value); }
        [Counting] public DateTimeOffset Moment { get => _moment; set => LastResult = SetPropertyValue(ref _moment, value); }
        [Counting] public DateTimeOffset? MomentN { get => _momentN; set => LastResult = SetPropertyValue(ref _momentN, value); }
        [Counting] public TimeSpan Span { get => _span; set => LastResult = SetPropertyValue(ref _span, value); }
        [Counting] public TimeSpan? SpanN { get => _spanN; set => LastResult = SetPropertyValue(ref _spanN, value); }
        [Counting] public bool Bool { get => _bool; set => LastResult = SetPropertyValue(ref _bool, value); }
        [Counting] public bool? BoolN { get => _boolN; set => LastResult = SetPropertyValue(ref _boolN, value); }
        [Counting] public Status Status { get => _status; set => LastResult = SetEnumPropertyValue(ref _status, value); }
        [Counting] public Status? StatusN { get => _statusN; set => LastResult = SetEnumPropertyValue(ref _statusN, value); }

        [Counting]
        public CustomerLookup Customer
        {
            get => _customer;
            set => LastResult = SetLookupPropertyValue<CustomerLookup, Customer>(ref _customer, value);
        }

        [Counting]
        public DomainEntityIdentity<Customer> CustomerId
        {
            get => _customerId;
            set => LastResult = SetPropertyValue(ref _customerId, value);
        }

        [Counting]
        public Disposable Resource
        {
            get => _resource;
            set => LastResult = SetObjectPropertyValue(ref _resource, value);
        }

        [Counting]
        public OrderLine Kid { get => _kid; set => LastResult = SetChildPropertyValue(ref _kid, value); }

        /// <summary>
        /// The value the last property setter returned.
        /// </summary>
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public bool LastResult { get; private set; }

        public void Clean() => MarkClean();

        public void SetSingleLineRaw(string value) => _singleLine = value;

        private string[] RulesManagerPropertyNames()
            => GetMetadata().PropertyNames.ToArray();
    }
}
