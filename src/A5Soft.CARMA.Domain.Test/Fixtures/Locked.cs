using System;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// An entity whose properties of each setter family are locked (<see cref="LockedProperties"/>), beside one
    /// unlocked property.
    /// </summary>
    public sealed class Locked : DomainEntity<Locked>
    {
        private string _name;
        private string _note;
        private decimal _amount;
        private double _rate;
        private DateTime _day;
        private bool _flag;
        private Status _status;
        private CustomerLookup _customer;
        private Disposable _resource;
        [ChildField(nameof(Kid))]
        private OrderLine _kid;

        public Locked(IDomainContext context) : base(context)
        {
            RegisterCurrentChildValues();
        }

        public override string[] LockedProperties => new[]
        {
            nameof(Note), nameof(Amount), nameof(Rate), nameof(Day), nameof(Flag), nameof(Status),
            nameof(Customer), nameof(Resource), nameof(Kid)
        };

        public string Name { get => _name; set => LastResult = SetPropertyValue(ref _name, value); }

        public string Note { get => _note; set => LastResult = SetPropertyValue(ref _note, value); }

        public decimal Amount { get => _amount; set => LastResult = SetPropertyValue(ref _amount, value, 2); }

        public double Rate { get => _rate; set => LastResult = SetPropertyValue(ref _rate, value, 2); }

        public DateTime Day { get => _day; set => LastResult = SetPropertyValue(ref _day, value); }

        public bool Flag { get => _flag; set => LastResult = SetPropertyValue(ref _flag, value); }

        public Status Status { get => _status; set => LastResult = SetEnumPropertyValue(ref _status, value); }

        public CustomerLookup Customer
        {
            get => _customer;
            set => LastResult = SetLookupPropertyValue<CustomerLookup, Customer>(ref _customer, value);
        }

        public Disposable Resource
        {
            get => _resource;
            set => LastResult = SetObjectPropertyValue(ref _resource, value, disposeOld: true);
        }

        public OrderLine Kid { get => _kid; set => LastResult = SetChildPropertyValue(ref _kid, value); }

        [System.ComponentModel.Browsable(false)]
        [A5Soft.CARMA.Domain.Metadata.DataAnnotations.IgnorePropertyMetadata]
        public bool LastResult { get; private set; }

        public void SetResourceRaw(Disposable value) => _resource = value;

        public void Clean() => MarkClean();
    }
}
