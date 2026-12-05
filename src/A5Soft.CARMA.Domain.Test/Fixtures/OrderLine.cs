using System;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// A child entity of an order: a required name (error), a non-negative quantity, a required note (warning).
    /// </summary>
    public sealed class OrderLine : DomainEntity<OrderLine, OrderLine.Dto>
    {
        private string _name;
        private int _qty;
        private string _note;

        public OrderLine(IDomainContext context) : base(context) { }

        /// <summary>
        /// A stored line (clean, not new).
        /// </summary>
        public OrderLine(IDomainContext context, string id) : base(context)
        {
            MarkOld(id);
        }

        public OrderLine(Dto dto, IDomainContext context) : base(dto, context)
        {
            _name = dto.Name;
            _qty = dto.Qty;
            _note = dto.Note;
        }

        public OrderLine(OrderLine source) : base(source)
        {
            _name = source._name;
            _qty = source._qty;
            _note = source._note;
        }

        protected override bool AllowPresetIdentity => true;

        [Required]
        public string Name
        {
            get => _name;
            set => SetPropertyValue(ref _name, value);
        }

        [MinValue(0, 0)]
        public int Qty
        {
            get => _qty;
            set => SetPropertyValue(ref _qty, value);
        }

        [Required(RuleSeverity.Warning)]
        public string Note
        {
            get => _note;
            set => SetPropertyValue(ref _note, value);
        }

        public OrderLine Preset(string id)
        {
            SetId(id);
            return this;
        }

        public void Old(string id) => MarkOld(id);

        public void New() => MarkNew();

        public void Clean() => MarkClean();

        public override Dto ToDto() => new Dto(this);

        public override string ToString() => $"Line {(null == Id ? "new" : Id.Key)}";

        [Serializable]
        public sealed class Dto : DomainEntityDto<OrderLine>
        {
            public Dto() { }

            public Dto(OrderLine line) : base(line)
            {
                Name = line._name;
                Qty = line._qty;
                Note = line._note;
            }

            public string Name { get; set; }

            public int Qty { get; set; }

            public string Note { get; set; }

            public override OrderLine ToEntity(IDomainContext context) => new OrderLine(this, context);
        }
    }
}
