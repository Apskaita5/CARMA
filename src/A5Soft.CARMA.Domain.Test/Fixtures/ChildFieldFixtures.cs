using System.Collections.ObjectModel;
using System.ComponentModel;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    // child field shapes: right, misused and invalid

    /// <summary>
    /// Two child fields of one type, both settable.
    /// </summary>
    public sealed class TwoFields : DomainObject<TwoFields>
    {
        [ChildField(nameof(A))]
        private OrderLine _a;
        [ChildField(nameof(B))]
        private OrderLine _b;

        public TwoFields(IDomainContext context) : base(context)
        {
            RegisterCurrentChildValues();
        }

        public OrderLine A { get => _a; set => SetChildPropertyValue(ref _a, value); }

        public OrderLine B { get => _b; set => SetChildPropertyValue(ref _b, value); }
    }

    /// <summary>
    /// A constructor assigning one child to two fields.
    /// </summary>
    public sealed class TwoFieldsShared : DomainObject<TwoFieldsShared>
    {
        [ChildField(nameof(A))]
        private OrderLine _a;
        [ChildField(nameof(B))]
        private OrderLine _b;

        public TwoFieldsShared(IDomainContext context, OrderLine line) : base(context)
        {
            _a = line;
            _b = line;
            RegisterCurrentChildValues();
        }

        public OrderLine A => _a;

        public OrderLine B => _b;
    }

    /// <summary>
    /// Two fields marked for one property: refused when the type is first created.
    /// </summary>
    public sealed class DuplicateChildField : DomainObject<DuplicateChildField>
    {
        [ChildField(nameof(Line))]
        private OrderLine _one;
        [ChildField(nameof(Line))]
        private OrderLine _two;

        public DuplicateChildField(IDomainContext context) : base(context) { }

        public OrderLine Line => _one ?? _two;
    }

    /// <summary>
    /// A value type marked as a child field: refused when the type is first created.
    /// </summary>
    public sealed class ValueTypeChildField : DomainObject<ValueTypeChildField>
    {
        [ChildField(nameof(Count))]
        private int _count;

        public ValueTypeChildField(IDomainContext context) : base(context) { }

        public int Count => _count;
    }

    /// <summary>
    /// A child list in a field declared by an interface (documented as not tracked as stateful).
    /// </summary>
    public sealed class InterfaceHolder : DomainObject<InterfaceHolder>
    {
        [ChildField(nameof(Lines))]
        private IBindingList _lines;

        public InterfaceHolder(IDomainContext context) : base(context)
        {
            _lines = new DomainBindingList<OrderLine>(this, nameof(Lines), context);
            RegisterCurrentChildValues();
        }

        public IBindingList Lines => _lines;

        public void Clean() => MarkClean();
    }

    /// <summary>
    /// A constructor that never calls RegisterCurrentChildValues.
    /// </summary>
    public sealed class NoRegister : DomainObject<NoRegister>
    {
        [ChildField(nameof(Lines))]
        private DomainBindingList<OrderLine> _lines;

        public NoRegister(IDomainContext context) : base(context)
        {
            _lines = new DomainBindingList<OrderLine>(this, nameof(Lines), context);
        }

        public DomainBindingList<OrderLine> Lines => _lines;

        public void Clean() => MarkClean();
    }

    /// <summary>
    /// A non-stateful collection child (INotifyCollectionChanged, not IBindingList).
    /// </summary>
    public sealed class TagsHolder : DomainObject<TagsHolder>
    {
        [ChildField(nameof(Tags))]
        private ObservableCollection<string> _tags;

        public TagsHolder(IDomainContext context) : base(context)
        {
            _tags = new ObservableCollection<string>();
            RegisterCurrentChildValues();
        }

        public ObservableCollection<string> Tags
        {
            get => _tags;
            set => SetChildPropertyValue(ref _tags, value);
        }

        public void Clean() => MarkClean();
    }
}
