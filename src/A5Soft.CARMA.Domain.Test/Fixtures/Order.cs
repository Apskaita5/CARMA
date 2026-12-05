using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// A root entity with a DTO: a property of each setter family, a child list, a child entity in a field, a
    /// non-stateful child field and a cached total recalculated on child changes. Its protected members are exposed
    /// through public wrappers for the tests.
    /// </summary>
    public sealed class Order : DomainEntity<Order, Order.Dto>
    {
        private string _name;
        private decimal _amount;
        private double _rate;
        private DateTime _date;
        private DateTime? _due;
        private DateTime _stamp;
        private Status _status;
        private Status? _filter;
        private Options _options;
        private Options? _optionsOrNull;
        private CustomerLookup _customer;
        private object _link;
        private Disposable _resource;
        private int _total;
        [ChildField(nameof(Lines))]
        private DomainBindingList<OrderLine> _lines;
        [ChildField(nameof(Address))]
        private Address _address;
        [ChildField(nameof(Tag))]
        private NotifyingThing _tag;
        // not a child field: for the "wrong field" case
        private Address _spare;

        public Order(IDomainContext context) : base(context)
        {
            _lines = new DomainBindingList<OrderLine>(this, nameof(Lines), context);
            _address = new Address(context);
            _tag = new NotifyingThing();
            RegisterCurrentChildValues();
        }

        public Order(Dto dto, IDomainContext context) : base(dto, context)
        {
            _name = dto.Name;
            _amount = dto.Amount;
            _rate = dto.Rate;
            _date = dto.Date;
            _due = dto.Due;
            _stamp = dto.Stamp;
            _status = dto.Status;
            _filter = dto.Filter;
            _options = dto.Options;
            _optionsOrNull = dto.OptionsOrNull;
            _lines = new DomainBindingList<OrderLine>(this, nameof(Lines), context);
            _lines.AddRange(dto.Lines.Select(l => l.ToEntity(context)));
            _lines.RestoreDeleted(dto.DeletedLines.Select(l => l.ToEntity(context)));
            _address = dto.Address?.ToEntity(context);
            _tag = new NotifyingThing();
            _total = _lines.Sum(l => l.Qty);
            RegisterCurrentChildValues();
        }

        protected override bool AllowPresetIdentity => true;

        #region Properties

        public string Name
        {
            get => _name;
            set => LastResult = SetPropertyValue(ref _name, value);
        }

        public decimal Amount
        {
            get => _amount;
            set => LastResult = SetPropertyValue(ref _amount, value, 2);
        }

        public double Rate
        {
            get => _rate;
            set => LastResult = SetPropertyValue(ref _rate, value, 2);
        }

        public DateTime Date
        {
            get => _date;
            set => LastResult = SetPropertyValue(ref _date, value);
        }

        public DateTime? Due
        {
            get => _due;
            set => LastResult = SetPropertyValue(ref _due, value);
        }

        public DateTime Stamp
        {
            get => _stamp;
            set => LastResult = SetPropertyValue(ref _stamp, value, ignoreTime: false);
        }

        public Status Status
        {
            get => _status;
            set => LastResult = SetEnumPropertyValue(ref _status, value);
        }

        public Status? Filter
        {
            get => _filter;
            set => LastResult = SetEnumPropertyValue(ref _filter, value);
        }

        public Options Options
        {
            get => _options;
            set => LastResult = SetEnumPropertyValue(ref _options, value);
        }

        public Options? OptionsOrNull
        {
            get => _optionsOrNull;
            set => LastResult = SetEnumPropertyValue(ref _optionsOrNull, value);
        }

        public CustomerLookup Customer
        {
            get => _customer;
            set => LastResult = SetLookupPropertyValue<CustomerLookup, Customer>(ref _customer, value);
        }

        public object Link
        {
            get => _link;
            set => LastResult = SetObjectPropertyValue(ref _link, value);
        }

        public Disposable Resource
        {
            get => _resource;
            set => LastResult = SetObjectPropertyValue(ref _resource, value, disposeOld: true);
        }

        /// <summary>
        /// A cached computed total: the lines' quantities, recalculated on a child change.
        /// </summary>
        public int Total => _total;

        public DomainBindingList<OrderLine> Lines => _lines;

        public Address Address
        {
            get => _address;
            set => LastResult = SetChildPropertyValue(ref _address, value);
        }

        public NotifyingThing Tag
        {
            get => _tag;
            set => LastResult = SetChildPropertyValue(ref _tag, value);
        }

        /// <summary>
        /// The value the last property setter returned.
        /// </summary>
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public bool LastResult { get; private set; }

        [Browsable(false)]
        [IgnorePropertyMetadata]
        public int ChildChangedCount { get; private set; }

        #endregion

        #region Wrappers of protected members

        public void Clean() => MarkClean();

        public void Dirty() => MarkDirty();

        public void DirtyQuietly() => MarkDirty(true);

        public void New() => MarkNew();

        public void Old(string id) => MarkOld(id);

        public void Del() => MarkDeleted();

        public void Preset(string id) => SetId(id);

        public void Raise(params string[] names) => OnPropertiesChanged(names);

        public void RaiseChanging(params string[] names) => OnPropertiesChanging(names);

        public void Changed(string name) => PropertyHasChanged(name);

        public void ChangedMany(params string[] names) => PropertiesHaveChanged(names);

        public void CheckRulesOf(params string[] names) => CheckPropertyRules(names);

        public string Ensure(string name) => EnsurePropertyName(name);

        public bool SetNameFromMethod(string value) => SetPropertyValue(ref _name, value);

        public bool SetNameNamed(string value) => SetPropertyValue(ref _name, value, propertyName: nameof(Name));

        public bool ApplyName(string value, Action postProcessing) => ApplyValue(nameof(Name), ref _name, value, postProcessing);

        public bool ApplyLink(object value) => ApplyValue(nameof(Link), ref _link, value, null);

        public void SetRateRaw(double value) => _rate = value;

        public void SetNameRaw(string value) => _name = value;

        public void SetAddressField(Address address) => SetChildField(nameof(Address), ref _address, address);

        public bool SetAddressThroughSpare(Address address)
            => SetChildPropertyValue(ref _spare, address, propertyName: nameof(Address));

        public bool SetNameWithIgnoreCase(string value)
            => SetPropertyValue(ref _name, value, ignoreCase: true, propertyName: nameof(Name));

        public bool SetNameUntrimmed(string value)
            => SetPropertyValue(ref _name, value, trimValue: false, propertyName: nameof(Name));

        public bool SetAmountDigits(decimal value, int digits)
            => SetPropertyValue(ref _amount, value, digits, propertyName: nameof(Amount));

        #endregion

        protected override void OnChildChanged(ChildChangedEventArgs e)
        {
            ChildChangedCount++;
            var total = _lines.Sum(l => l.Qty);
            if (total != _total)
            {
                _total = total;
                OnPropertyChanged(nameof(Total));
            }
            base.OnChildChanged(e);
        }

        public override Dto ToDto() => new Dto(this);

        [Serializable]
        public sealed class Dto : DomainEntityDto<Order>
        {
            public Dto() { }

            public Dto(Order order) : base(order)
            {
                Name = order._name;
                Amount = order._amount;
                Rate = order._rate;
                Date = order._date;
                Due = order._due;
                Stamp = order._stamp;
                Status = order._status;
                Filter = order._filter;
                Options = order._options;
                OptionsOrNull = order._optionsOrNull;
                Lines = order._lines.Select(l => l.ToDto()).ToList();
                DeletedLines = order._lines.DeletedList.Select(l => l.ToDto()).ToList();
                Address = order._address?.ToDto();
            }

            public string Name { get; set; }
            public decimal Amount { get; set; }
            public double Rate { get; set; }
            public DateTime Date { get; set; }
            public DateTime? Due { get; set; }
            public DateTime Stamp { get; set; }
            public Status Status { get; set; }
            public Status? Filter { get; set; }
            public Options Options { get; set; }
            public Options? OptionsOrNull { get; set; }
            public List<OrderLine.Dto> Lines { get; set; } = new List<OrderLine.Dto>();
            public List<OrderLine.Dto> DeletedLines { get; set; } = new List<OrderLine.Dto>();
            public Address.Dto Address { get; set; }

            public override Order ToEntity(IDomainContext context) => new Order(this, context);
        }
    }
}
