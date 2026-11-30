using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Default implementation of <see cref="ILookupDisplayMetadata"/> using <see cref="LookupDisplayAttribute"/>.
    /// </summary>
    internal sealed class LookupDisplayMetadata : ILookupDisplayMetadata
    {
        private static readonly IReadOnlyList<string> _noMembers = Array.Empty<string>();
        private readonly IPropertyMetadata _selected;


        internal LookupDisplayMetadata(LookupDisplayAttribute attribute,
            IReadOnlyDictionary<string, IPropertyMetadata> properties)
        {
            if (null == properties) throw new ArgumentNullException(nameof(properties));

            if (null == attribute)
            {
                ListMembers = _noMembers;
                return;
            }

            SelectedMember = attribute.SelectedMember;
            properties.TryGetValue(SelectedMember, out _selected);
            ListMembers = attribute.ListMembers.Length > 0
                ? attribute.ListMembers.ToList().AsReadOnly()
                : _noMembers;
        }


        /// <inheritdoc cref="ILookupDisplayMetadata.SelectedMember" />
        public string SelectedMember { get; }

        /// <inheritdoc cref="ILookupDisplayMetadata.ListMembers" />
        public IReadOnlyList<string> ListMembers { get; }


        /// <inheritdoc cref="ILookupDisplayMetadata.GetSelectedText" />
        public string GetSelectedText(object lookup)
        {
            if (null == lookup) return string.Empty;
            if (null == _selected) return lookup.ToString() ?? string.Empty;

            var value = _selected.GetValue(lookup);
            if (null == value) return string.Empty;
            if (null != _selected.EnumMetadata) return _selected.EnumMetadata.GetDisplayName(value);
            return Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;
        }
    }
}
