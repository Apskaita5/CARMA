using System;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// An id-less object (query criteria) with a rule referencing another property.
    /// </summary>
    public sealed class Criteria : DomainObject<Criteria>
    {
        private DateTime? _from;
        private DateTime? _to;
        private Status? _filter;

        public Criteria(IDomainContext context) : base(context) { }

        public DateTime? From
        {
            get => _from;
            set => SetPropertyValue(ref _from, value);
        }

        [GreaterThan(nameof(From))]
        public DateTime? To
        {
            get => _to;
            set => SetPropertyValue(ref _to, value);
        }

        public Status? Filter
        {
            get => _filter;
            set => SetEnumPropertyValue(ref _filter, value);
        }

        public void Clean() => MarkClean();

        public void Del() => MarkDeleted();
    }
}
