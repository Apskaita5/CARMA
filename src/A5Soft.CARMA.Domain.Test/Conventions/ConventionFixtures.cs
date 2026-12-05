using System.ComponentModel;
using A5Soft.CARMA.Domain.Tests.Fixtures;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    // types the ChildFields convention checks; most are deliberately wrong and never created

    public sealed class GoodChildren : DomainObject<GoodChildren>
    {
        [ChildField(nameof(Lines))]
        private DomainBindingList<OrderLine> _lines;

        public GoodChildren(IDomainContext context) : base(context)
        {
            _lines = new DomainBindingList<OrderLine>(this, nameof(Lines), context);
            RegisterCurrentChildValues();
        }

        public DomainBindingList<OrderLine> Lines => _lines;
    }

    public sealed class UnmarkedStateful : DomainObject<UnmarkedStateful>
    {
        private OrderLine _line;

        public UnmarkedStateful(IDomainContext context) : base(context) { }

        public OrderLine Line => _line;
    }

    public sealed class MarkedUnknownProperty : DomainObject<MarkedUnknownProperty>
    {
        [ChildField("NoSuchProperty")]
        private OrderLine _line;

        public MarkedUnknownProperty(IDomainContext context) : base(context) { }

        public OrderLine Line => _line;
    }

    public sealed class MarkedWrongPropertyType : DomainObject<MarkedWrongPropertyType>
    {
        [ChildField(nameof(Text))]
        private OrderLine _line;

        public MarkedWrongPropertyType(IDomainContext context) : base(context) { }

        public string Text => _line?.Name;
    }

    public sealed class WrongListName : DomainObject<WrongListName>
    {
        [ChildField(nameof(Lines))]
        private DomainBindingList<OrderLine> _lines;
        [ChildField(nameof(Other))]
        private DomainBindingList<OrderLine> _other;

        public WrongListName(IDomainContext context) : base(context)
        {
            _lines = new DomainBindingList<OrderLine>(this, nameof(Other), context);
            _other = new DomainBindingList<OrderLine>(this, nameof(Other), context);
            RegisterCurrentChildValues();
        }

        public DomainBindingList<OrderLine> Lines => _lines;

        public DomainBindingList<OrderLine> Other => _other;
    }

    public sealed class InterfaceChildren : DomainObject<InterfaceChildren>
    {
        private IBindingList _unmarked;
        [ChildField(nameof(Marked))]
        private IBindingList _marked;

        public InterfaceChildren(IDomainContext context) : base(context)
        {
            _unmarked = new DomainBindingList<OrderLine>(context);
            _marked = new DomainBindingList<OrderLine>(this, nameof(Marked), context);
            RegisterCurrentChildValues();
        }

        public IBindingList Unmarked => _unmarked;

        public IBindingList Marked => _marked;
    }

    public sealed class NotRegistered : DomainObject<NotRegistered>
    {
        [ChildField(nameof(Lines))]
        private DomainBindingList<OrderLine> _lines;
        [ChildField(nameof(Other))]
        private DomainBindingList<OrderLine> _other;

        public NotRegistered(IDomainContext context) : base(context)
        {
            _lines = new DomainBindingList<OrderLine>(this, nameof(Lines), context);
        }

        public NotRegistered(IDomainContext context, bool early) : base(context)
        {
            RegisterCurrentChildValues();
            _other = new DomainBindingList<OrderLine>(this, nameof(Other), context);
        }

        public NotRegistered(IDomainContext context, int none) : base(context)
        {
            _lines = null;
        }

        public DomainBindingList<OrderLine> Lines => _lines;

        public DomainBindingList<OrderLine> Other => _other;
    }
}
