using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Default implementation of <see cref="IEnumValueMetadata"/> using <see cref="DisplayAttribute"/>.
    /// </summary>
    internal sealed class EnumValueMetadata : IEnumValueMetadata
    {
        private readonly DisplayAttribute _display;
        private readonly Assembly _assembly;


        internal EnumValueMetadata(FieldInfo field, long rawValue)
        {
            if (null == field) throw new ArgumentNullException(nameof(field));

            Name = field.Name;
            Value = field.GetValue(null);
            RawValue = rawValue;
            _assembly = field.DeclaringType?.Assembly;
            _display = field.GetCustomAttributes(typeof(DisplayAttribute), false)
                .OfType<DisplayAttribute>().FirstOrDefault();
            Order = _display?.GetOrder() ?? DisplayAttribute.DefaultOrder;
            IsObsolete = field.IsDefined(typeof(ObsoleteAttribute), false);
            IsSingleBit = EnumInfo.IsSingleBit(rawValue);
        }


        /// <inheritdoc cref="IEnumValueMetadata.Name" />
        public string Name { get; }

        /// <inheritdoc cref="IEnumValueMetadata.Value" />
        public object Value { get; }

        /// <inheritdoc cref="IEnumValueMetadata.RawValue" />
        public long RawValue { get; }

        /// <inheritdoc cref="IEnumValueMetadata.Order" />
        public int Order { get; }

        /// <inheritdoc cref="IEnumValueMetadata.IsObsolete" />
        public bool IsObsolete { get; }

        /// <inheritdoc cref="IEnumValueMetadata.IsSingleBit" />
        public bool IsSingleBit { get; }

        internal DisplayAttribute Display => _display;


        /// <inheritdoc cref="IEnumValueMetadata.GetDisplayName" />
        public string GetDisplayName() => Resolve(DisplayAttribute.NameMember) ?? Name;

        /// <inheritdoc cref="IEnumValueMetadata.GetDisplayShortName" />
        public string GetDisplayShortName() => Resolve(DisplayAttribute.ShortNameMember) ?? GetDisplayName();

        /// <inheritdoc cref="IEnumValueMetadata.GetDisplayDescription" />
        public string GetDisplayDescription() => Resolve(DisplayAttribute.DescriptionMember) ?? string.Empty;


        private string Resolve(string member)
        {
            if (null == _display) return null;
            return ResourceResolver.Resolve(_assembly, _display.Key, member);
        }
    }
}
