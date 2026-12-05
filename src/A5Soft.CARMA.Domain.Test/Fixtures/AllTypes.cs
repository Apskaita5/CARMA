using System;
using System.ComponentModel;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// A property per value-type setter (and its nullable form); each records what its setter returned.
    /// </summary>
    public sealed class AllTypes : DomainObject<AllTypes>
    {
        private int _int; private int? _intN;
        private uint _uint; private uint? _uintN;
        private short _short; private short? _shortN;
        private ushort _ushort; private ushort? _ushortN;
        private byte _byte; private byte? _byteN;
        private sbyte _sbyte; private sbyte? _sbyteN;
        private long _long; private long? _longN;
        private ulong _ulong; private ulong? _ulongN;
        private char _char; private char? _charN;
        private Guid _guid; private Guid? _guidN;
        private bool _bool; private bool? _boolN;
        private decimal? _decimalN; private double? _doubleN;

        public AllTypes(IDomainContext context) : base(context) { }

        public int Int { get => _int; set => LastResult = SetPropertyValue(ref _int, value); }
        public int? IntN { get => _intN; set => LastResult = SetPropertyValue(ref _intN, value); }
        public uint UInt { get => _uint; set => LastResult = SetPropertyValue(ref _uint, value); }
        public uint? UIntN { get => _uintN; set => LastResult = SetPropertyValue(ref _uintN, value); }
        public short Short { get => _short; set => LastResult = SetPropertyValue(ref _short, value); }
        public short? ShortN { get => _shortN; set => LastResult = SetPropertyValue(ref _shortN, value); }
        public ushort UShort { get => _ushort; set => LastResult = SetPropertyValue(ref _ushort, value); }
        public ushort? UShortN { get => _ushortN; set => LastResult = SetPropertyValue(ref _ushortN, value); }
        public byte Byte { get => _byte; set => LastResult = SetPropertyValue(ref _byte, value); }
        public byte? ByteN { get => _byteN; set => LastResult = SetPropertyValue(ref _byteN, value); }
        public sbyte SByte { get => _sbyte; set => LastResult = SetPropertyValue(ref _sbyte, value); }
        public sbyte? SByteN { get => _sbyteN; set => LastResult = SetPropertyValue(ref _sbyteN, value); }
        public long Long { get => _long; set => LastResult = SetPropertyValue(ref _long, value); }
        public long? LongN { get => _longN; set => LastResult = SetPropertyValue(ref _longN, value); }
        public ulong ULong { get => _ulong; set => LastResult = SetPropertyValue(ref _ulong, value); }
        public ulong? ULongN { get => _ulongN; set => LastResult = SetPropertyValue(ref _ulongN, value); }
        public char Char { get => _char; set => LastResult = SetPropertyValue(ref _char, value); }
        public char? CharN { get => _charN; set => LastResult = SetPropertyValue(ref _charN, value); }
        public Guid Guid { get => _guid; set => LastResult = SetPropertyValue(ref _guid, value); }
        public Guid? GuidN { get => _guidN; set => LastResult = SetPropertyValue(ref _guidN, value); }
        public bool Bool { get => _bool; set => LastResult = SetPropertyValue(ref _bool, value); }
        public bool? BoolN { get => _boolN; set => LastResult = SetPropertyValue(ref _boolN, value); }
        public decimal? DecimalN { get => _decimalN; set => LastResult = SetPropertyValue(ref _decimalN, value, 2); }
        public double? DoubleN { get => _doubleN; set => LastResult = SetPropertyValue(ref _doubleN, value, 2); }

        [Browsable(false)]
        [IgnorePropertyMetadata]
        public bool LastResult { get; private set; }

        public void Clean() => MarkClean();
    }
}
