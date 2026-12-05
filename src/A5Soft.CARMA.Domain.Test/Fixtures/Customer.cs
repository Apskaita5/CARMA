namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// An entity referenced by a lookup.
    /// </summary>
    public sealed class Customer : DomainEntity<Customer>
    {
        public Customer(IDomainContext context) : base(context) { }
    }

    /// <summary>
    /// A lookup of a customer: filled by a repository's derived class (<see cref="TestCustomerLookup"/>), and by the
    /// serialization constructor.
    /// </summary>
    public class CustomerLookup : LookupBase<Customer>
    {
        protected CustomerLookup() { }

        [SerializationConstructor]
        private CustomerLookup(DomainEntityIdentity<Customer> id, string name)
        {
            Id = id;
            Name = name;
        }

        public string Name { get; protected set; }

        public override bool Match(string searchString) => searchString.IsFoundInAny(Name);
    }

    /// <summary>
    /// The repository's derived class of <see cref="CustomerLookup"/>, as a repository fills one.
    /// </summary>
    public sealed class TestCustomerLookup : CustomerLookup
    {
        public TestCustomerLookup(string id, string name)
        {
            Id = id;
            Name = name;
        }
    }
}
