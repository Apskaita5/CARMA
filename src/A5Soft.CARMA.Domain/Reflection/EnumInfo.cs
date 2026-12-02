using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Reflection
{
    /// <summary>
    /// What an enum type defines: its values, as raw (64 bit) numbers too, and for a [Flags] enum its bits. One
    /// instance per type (<see cref="Get"/>), shared by the value setters and the metadata.
    /// </summary>
    /// <remarks>A value of a [Flags] enum is defined if every bit it has is a bit of a value the enum declares; a
    /// value of any other enum, if the enum declares it. By the domain conventions, every bit of a [Flags] enum is
    /// declared as a value of its own (<see cref="UndeclaredBits"/> is zero), so that each can be shown and
    /// set.</remarks>
    public sealed class EnumInfo
    {
        private static readonly ConcurrentDictionary<Type, EnumInfo> Cache = new ConcurrentDictionary<Type, EnumInfo>();

        private readonly HashSet<long> _rawValues;


        private EnumInfo(Type enumType)
        {
            EnumType = enumType;
            UnderlyingType = Enum.GetUnderlyingType(enumType);
            IsFlags = enumType.IsDefined(typeof(FlagsAttribute), false);

            Values = enumType.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => f.GetValue(null))
                .ToList()
                .AsReadOnly();
            _rawValues = new HashSet<long>(Values.Select(ToRaw));
            DefinedBits = _rawValues.Aggregate(0L, (bits, v) => bits | v);
            SingleBits = _rawValues.Where(IsSingleBit).Aggregate(0L, (bits, v) => bits | v);
        }


        /// <summary>
        /// Gets the enum info of an enum type.
        /// </summary>
        /// <param name="enumType">an enum type</param>
        /// <exception cref="ArgumentNullException">the type is null</exception>
        /// <exception cref="ArgumentException">the type is not an enum</exception>
        public static EnumInfo Get(Type enumType)
        {
            if (null == enumType) throw new ArgumentNullException(nameof(enumType));
            if (!enumType.IsEnum) throw new ArgumentException($"Type {enumType.FullName} is not an enum.",
                nameof(enumType));

            return Cache.GetOrAdd(enumType, t => new EnumInfo(t));
        }

        /// <summary>
        /// Gets whether a raw value has exactly one bit set.
        /// </summary>
        /// <param name="raw">a raw value</param>
        public static bool IsSingleBit(long raw) => raw != 0 && (raw & (raw - 1)) == 0;


        /// <summary>
        /// Gets the enum type.
        /// </summary>
        public Type EnumType { get; }

        /// <summary>
        /// Gets the enum's underlying integral type.
        /// </summary>
        public Type UnderlyingType { get; }

        /// <summary>
        /// Gets whether the enum is a [Flags] enum.
        /// </summary>
        public bool IsFlags { get; }

        /// <summary>
        /// Gets the values the enum declares, in their declaration order (aliases included).
        /// </summary>
        public IReadOnlyList<object> Values { get; }

        /// <summary>
        /// Gets the bits of all the values the enum declares.
        /// </summary>
        public long DefinedBits { get; }

        /// <summary>
        /// Gets the bits of the single-bit values the enum declares.
        /// </summary>
        public long SingleBits { get; }

        /// <summary>
        /// Gets the bits that only combined values have (not declared as values of their own); zero by the domain
        /// conventions for a [Flags] enum.
        /// </summary>
        public long UndeclaredBits => DefinedBits & ~SingleBits;


        /// <summary>
        /// Gets the raw (64 bit) value of a value of the enum (or of a number of its underlying type).
        /// </summary>
        /// <param name="value">the value</param>
        /// <exception cref="ArgumentNullException">the value is null</exception>
        /// <exception cref="ArgumentException">the value is of another enum type</exception>
        public long ToRaw(object value)
        {
            if (null == value) throw new ArgumentNullException(nameof(value));
            if (value is Enum && value.GetType() != EnumType) throw new ArgumentException(
                $"Value of type {value.GetType().FullName} is not of enum type {EnumType.FullName}.", nameof(value));

            return UnderlyingType == typeof(ulong)
                ? unchecked((long)Convert.ToUInt64(value, CultureInfo.InvariantCulture))
                : Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Gets whether a value is one the enum defines (for a [Flags] enum, a combination of its bits).
        /// </summary>
        /// <param name="value">the value</param>
        public bool IsDefined(object value) => null != value && GetUndefinedBits(value) == 0
            && (IsFlags || _rawValues.Contains(ToRaw(value)));

        /// <summary>
        /// Gets the part of a value the enum does not define: for a [Flags] enum, the bits of no declared value; for
        /// any other, the whole value if the enum does not declare it; zero for null.
        /// </summary>
        /// <param name="value">the value</param>
        public long GetUndefinedBits(object value)
        {
            if (null == value) return 0;
            var raw = ToRaw(value);

            if (!IsFlags) return _rawValues.Contains(raw) ? 0 : raw;
            return raw & ~DefinedBits;
        }
    }
}
