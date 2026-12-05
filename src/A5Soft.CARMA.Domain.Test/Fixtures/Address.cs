using System;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// A child entity held in a child field, with a child of its own (a grandchild of the order).
    /// </summary>
    public sealed class Address : DomainEntity<Address, Address.Dto>
    {
        private string _street;
        [ChildField(nameof(Kid))]
        private AddressKid _kid;

        public Address(IDomainContext context) : base(context)
        {
            _kid = new AddressKid(context);
            RegisterCurrentChildValues();
        }

        public Address(Dto dto, IDomainContext context) : base(dto, context)
        {
            _street = dto.Street;
            _kid = new AddressKid(context, dto.KidName);
            RegisterCurrentChildValues();
        }

        public string Street
        {
            get => _street;
            set => SetPropertyValue(ref _street, value);
        }

        public AddressKid Kid => _kid;

        public void Clean() => MarkClean();

        public override Dto ToDto() => new Dto(this);

        [Serializable]
        public sealed class Dto : DomainEntityDto<Address>
        {
            public Dto() { }

            public Dto(Address address) : base(address)
            {
                Street = address._street;
                KidName = address._kid?.Name;
            }

            public string Street { get; set; }

            public string KidName { get; set; }

            public override Address ToEntity(IDomainContext context) => new Address(this, context);
        }
    }

    /// <summary>
    /// An id-less child object of an address.
    /// </summary>
    public sealed class AddressKid : DomainObject<AddressKid>
    {
        private string _name;

        public AddressKid(IDomainContext context) : base(context) { }

        public AddressKid(IDomainContext context, string name) : base(context)
        {
            _name = name;
        }

        public string Name
        {
            get => _name;
            set => SetPropertyValue(ref _name, value);
        }

        public void Clean() => MarkClean();
    }
}
