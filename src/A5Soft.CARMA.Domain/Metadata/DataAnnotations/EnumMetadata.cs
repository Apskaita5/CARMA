using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Default implementation of <see cref="IEnumMetadata"/> using <see cref="DisplayAttribute"/>.
    /// </summary>
    /// <remarks>Reflection, attributes, the lookups by value and name and the order of the flags are built once per
    /// enum type; the texts are resolved on every call (current UI culture).</remarks>
    internal sealed class EnumMetadata : IEnumMetadata
    {
        private readonly Dictionary<long, EnumValueMetadata> _byValue = new Dictionary<long, EnumValueMetadata>();
        private readonly Dictionary<string, EnumValueMetadata> _byName;
        private readonly EnumValueMetadata[] _flagParts;     // non-zero, most bits first
        private readonly EnumValueMetadata[] _singleBits;    // distinct single bit values in display order
        private readonly long _definedBits;


        internal EnumMetadata(Type enumType)
        {
            if (null == enumType) throw new ArgumentNullException(nameof(enumType));
            if (!enumType.IsEnum) throw new ArgumentException(
                $"Type {enumType.FullName} is not an enum type.", nameof(enumType));

            var violations = DomainConventions.ValidateEnum(enumType);
            if (violations.Count > 0) throw new InvalidOperationException(
                ConventionViolation.Format($"Enum {enumType.FullName}", violations));

            EnumType = enumType;
            UnderlyingType = Enum.GetUnderlyingType(enumType);
            IsFlags = enumType.IsDefined(typeof(FlagsAttribute), false);

            var values = enumType.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => new EnumValueMetadata(f, ToRaw(f.GetValue(null))))
                .ToList();

            var ordered = values.OrderBy(v => v.Order).ThenBy(v => v.RawValue).ToList();
            Values = ordered.AsReadOnly();
            _byName = values.ToDictionary(v => v.Name, StringComparer.Ordinal);
            foreach (var value in values)
            {
                if (!_byValue.ContainsKey(value.RawValue)) _byValue.Add(value.RawValue, value);  // alias: first declared
            }

            _flagParts = values.Where(v => v.RawValue != 0)
                .OrderByDescending(v => BitCount(v.RawValue)).ThenBy(v => v.Order).ToArray();
            _singleBits = ordered.Where(v => v.IsSingleBit)
                .GroupBy(v => v.RawValue).Select(g => g.First()).ToArray();
            _definedBits = _singleBits.Aggregate(0L, (bits, v) => bits | v.RawValue);
        }


        /// <inheritdoc cref="IEnumMetadata.EnumType" />
        public Type EnumType { get; }

        /// <inheritdoc cref="IEnumMetadata.UnderlyingType" />
        public Type UnderlyingType { get; }

        /// <inheritdoc cref="IEnumMetadata.IsFlags" />
        public bool IsFlags { get; }

        /// <inheritdoc cref="IEnumMetadata.Values" />
        public IReadOnlyList<IEnumValueMetadata> Values { get; }


        /// <inheritdoc cref="IEnumMetadata.GetValueMetadata(object)" />
        public IEnumValueMetadata GetValueMetadata(object value)
            => null == value ? null : (_byValue.TryGetValue(ToRaw(value), out var result) ? result : null);

        /// <inheritdoc cref="IEnumMetadata.GetValueMetadata(string)" />
        public IEnumValueMetadata GetValueMetadata(string name)
            => null == name ? null : (_byName.TryGetValue(name, out var result) ? result : null);

        /// <inheritdoc cref="IEnumMetadata.GetDisplayName" />
        public string GetDisplayName(object value) => Format(value, v => v.GetDisplayName());

        /// <inheritdoc cref="IEnumMetadata.GetDisplayShortName" />
        public string GetDisplayShortName(object value) => Format(value, v => v.GetDisplayShortName());

        /// <inheritdoc cref="IEnumMetadata.GetDisplayDescription" />
        public string GetDisplayDescription(object value) => Format(value, v => v.GetDisplayDescription());

        /// <inheritdoc cref="IEnumMetadata.GetSetFlags" />
        public IReadOnlyList<IEnumValueMetadata> GetSetFlags(object value)
        {
            if (null == value) return Array.Empty<IEnumValueMetadata>();
            var raw = ToRaw(value);

            if (!IsFlags)
            {
                return _byValue.TryGetValue(raw, out var exact)
                    ? new IEnumValueMetadata[] { exact }
                    : Array.Empty<IEnumValueMetadata>();
            }

            return _singleBits.Where(v => (raw & v.RawValue) == v.RawValue).ToArray();
        }

        /// <inheritdoc cref="IEnumMetadata.GetUndefinedBits" />
        public long GetUndefinedBits(object value)
        {
            if (null == value) return 0;
            var raw = ToRaw(value);

            if (!IsFlags) return _byValue.ContainsKey(raw) ? 0 : raw;
            return raw & ~_definedBits;
        }

        /// <inheritdoc cref="IEnumMetadata.ToggleFlag" />
        public object ToggleFlag(object value, IEnumValueMetadata flag)
        {
            if (null == flag) throw new ArgumentNullException(nameof(flag));
            if (!IsFlags) throw new InvalidOperationException($"Enum {EnumType.FullName} is not a flags enum.");
            if (!flag.IsSingleBit || !_byValue.ContainsKey(flag.RawValue) || flag.Value?.GetType() != EnumType)
                throw new ArgumentException($"Value {flag.Name} is not a single bit value of {EnumType.FullName}.",
                    nameof(flag));

            var raw = (null == value ? 0 : ToRaw(value)) ^ flag.RawValue;
            return UnderlyingType == typeof(ulong)
                ? Enum.ToObject(EnumType, unchecked((ulong)raw))
                : Enum.ToObject(EnumType, raw);
        }


        private string Format(object value, Func<EnumValueMetadata, string> selector)
        {
            if (null == value) return string.Empty;
            var raw = ToRaw(value);

            if (_byValue.TryGetValue(raw, out var exact)) return selector(exact);
            if (!IsFlags || raw == 0) return ToEnumString(value);

            var parts = new List<EnumValueMetadata>();
            var remaining = raw;
            foreach (var part in _flagParts)
            {
                if ((remaining & part.RawValue) != part.RawValue) continue;
                parts.Add(part);
                remaining &= ~part.RawValue;
                if (remaining == 0) break;
            }
            if (remaining != 0) return ToEnumString(value);   // undefined bits

            return string.Join(", ", parts.OrderBy(p => p.Order).ThenBy(p => p.RawValue)
                .Select(selector).Where(s => !s.IsNullOrWhiteSpace()));
        }

        private string ToEnumString(object value)
            => value.GetType() == EnumType ? value.ToString() : Enum.ToObject(EnumType, value).ToString();

        private long ToRaw(object value)
        {
            if (value is Enum && value.GetType() != EnumType) throw new ArgumentException(
                $"Value of type {value.GetType().FullName} is not of enum type {EnumType.FullName}.", nameof(value));

            return UnderlyingType == typeof(ulong)
                ? unchecked((long)Convert.ToUInt64(value, CultureInfo.InvariantCulture))
                : Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }

        private static int BitCount(long value)    // no BitOperations in netstandard2.1
        {
            var bits = unchecked((ulong)value);
            var count = 0;
            while (bits != 0)
            {
                bits &= bits - 1;
                count++;
            }
            return count;
        }
    }
}
