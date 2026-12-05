using System.Collections.Generic;
using A5Soft.CARMA.Domain.Conventions;
using System.Collections.Immutable;

namespace A5Soft.CARMA.Domain.Tests.Fixtures.Lookups.Bad
{
    // One convention finding per type (Carma.ReadOnlyShape): each test runs the rule over one of them.

    public sealed class SealedLookup : LookupBase<Client>
    {
#pragma warning disable CS0628 // protected in a sealed class: what the rule wants, apart from the sealing
        protected SealedLookup() { }
#pragma warning restore CS0628
        [SerializationConstructor] private SealedLookup(DomainEntityIdentity<Client> id) { Id = id; }
        public override bool Match(string searchString) => true;
    }

    public class PublicCtorLookup : LookupBase<Client>
    {
        protected PublicCtorLookup() { }
        public PublicCtorLookup(string id) { Id = id; }
        [SerializationConstructor] private PublicCtorLookup(DomainEntityIdentity<Client> id) { Id = id; }
        public override bool Match(string searchString) => true;
    }

    public class NoParameterlessLookup : LookupBase<Client>
    {
        [SerializationConstructor] private NoParameterlessLookup(DomainEntityIdentity<Client> id) { Id = id; }
        public override bool Match(string searchString) => true;
    }

    public class PrivateParameterlessLookup : LookupBase<Client>
    {
        private PrivateParameterlessLookup() { }
        [SerializationConstructor] private PrivateParameterlessLookup(DomainEntityIdentity<Client> id) { Id = id; }
        public override bool Match(string searchString) => true;
    }

    public class NoSerializationCtorLookup : LookupBase<Client>
    {
        protected NoSerializationCtorLookup() { }
        public override bool Match(string searchString) => true;
    }

    public class ProtectedSerializationCtorLookup : LookupBase<Client>
    {
        protected ProtectedSerializationCtorLookup() { }
        [SerializationConstructor] protected ProtectedSerializationCtorLookup(DomainEntityIdentity<Client> id) { Id = id; }
        public override bool Match(string searchString) => true;
    }

    public class PublicFieldLookup : LookupBase<Client>
    {
        public string Name;
        protected PublicFieldLookup() { }
        [SerializationConstructor] private PublicFieldLookup(DomainEntityIdentity<Client> id) { Id = id; }
        public override bool Match(string searchString) => true;
    }

    public class PublicSetterLookup : LookupBase<Client>
    {
        protected PublicSetterLookup() { }
        [SerializationConstructor] private PublicSetterLookup(DomainEntityIdentity<Client> id, string name) { Id = id; Name = name; }
        public string Name { get; set; }
        public override bool Match(string searchString) => true;
    }

    public class PublicSetterRow : QueryResultItemBase
    {
        protected PublicSetterRow() { }
        [SerializationConstructor] private PublicSetterRow(string name) { Name = name; }
        public string Name { get; set; }
        public override bool Match(string searchString) => true;
    }

    public class CalculatedLookup : LookupBase<Client>
    {
        protected CalculatedLookup() { }
        [SerializationConstructor] private CalculatedLookup(DomainEntityIdentity<Client> id, string name) { Id = id; Name = name; }
        public string Name { get; protected set; }
        public bool HasName => !string.IsNullOrEmpty(Name);
        public override bool Match(string searchString) => true;
    }

    public class PrivateSetterLookup : LookupBase<Client>
    {
        protected PrivateSetterLookup() { }
        [SerializationConstructor] private PrivateSetterLookup(DomainEntityIdentity<Client> id, string name) { Id = id; Name = name; }
        public string Name { get; private set; }
        public override bool Match(string searchString) => true;
    }

    /// <summary>A query row may hold calculated values (private setter, getter-only).</summary>
    public class CalculatedRow : QueryResultItemBase
    {
        protected CalculatedRow() { }
        [SerializationConstructor] private CalculatedRow(decimal total, decimal vat) { Total = total; Vat = vat; }
        public decimal Total { get; protected set; }
        public decimal Vat { get; private set; }
        public decimal Gross => Total + Vat;
        public override bool Match(string searchString) => true;
    }

    public class MissingProtectedValueRow : QueryResultItemBase
    {
        protected MissingProtectedValueRow() { }
        [SerializationConstructor] private MissingProtectedValueRow(string a) { A = a; }
        public string A { get; protected set; }
        public string B { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class MissingAutoGetterRow : QueryResultItemBase
    {
        protected MissingAutoGetterRow() { }
        [SerializationConstructor] private MissingAutoGetterRow(string a) { A = a; }
        public string A { get; protected set; }
        public string B { get; }
        public override bool Match(string searchString) => true;
    }

    public class MissingFieldGetterRow : QueryResultItemBase
    {
        private decimal _vat;
        protected MissingFieldGetterRow() { }
        [SerializationConstructor] private MissingFieldGetterRow(decimal total) { Total = total; }
        public decimal Total { get; protected set; }
        public decimal Vat => _vat;
        public override void CalculateSubtotals() => _vat = Total * 0.21m;
        public override bool Match(string searchString) => true;
    }

    public class TwoFieldGetterRow : QueryResultItemBase
    {
        private decimal _a;
        private decimal _b;
        protected TwoFieldGetterRow() { }
        [SerializationConstructor] private TwoFieldGetterRow(decimal total) { Total = total; }
        public decimal Total { get; protected set; }
        public decimal Sum => _a + _b;
        public override bool Match(string searchString) => true;
    }

    public class MissingIdLookup : LookupBase<Client>
    {
        protected MissingIdLookup() { }
        [SerializationConstructor] private MissingIdLookup(string name) { Name = name; }
        public string Name { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class MissingIdRow : EntityQueryResultItemBase<Invoice>
    {
        protected MissingIdRow() { }
        [SerializationConstructor] private MissingIdRow(string number) { Number = number; }
        public string Number { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    /// <summary>A repository class that adds a public member.</summary>
    public sealed class LeakyClientLookupMap : ClientLookup
    {
        public LeakyClientLookupMap(string id) { Id = id; }
        public void Rename(string name) => Name = name;
    }

    /// <summary>A variant of a concrete lookup (A11): crosses the wire as itself.</summary>
    public class VatClientLookup : ClientLookup
    {
        protected VatClientLookup() { }
        [SerializationConstructor]
        private VatClientLookup(DomainEntityIdentity<Client> id, string name, string code, string vatCode)
        {
            Id = id;
            Name = name;
            Code = code;
            VatCode = vatCode;
        }
        public string VatCode { get; protected set; }
    }

    public class JoinedLookup : LookupBase<ContactPerson>
    {
        protected JoinedLookup() { }
        [SerializationConstructor] private JoinedLookup(DomainEntityIdentity<ContactPerson> id, ClientLookup client) { Id = id; Client = client; }
        public ClientLookup Client { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class JoinedArrayLookup : LookupBase<ContactPerson>
    {
        protected JoinedArrayLookup() { }
        [SerializationConstructor] private JoinedArrayLookup(DomainEntityIdentity<ContactPerson> id, ClientLookup[] clients) { Id = id; Clients = clients; }
        public ClientLookup[] Clients { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class JoinedListLookup : LookupBase<ContactPerson>
    {
        protected JoinedListLookup() { }
        [SerializationConstructor] private JoinedListLookup(DomainEntityIdentity<ContactPerson> id, IReadOnlyList<ClientLookup> clients) { Id = id; Clients = clients; }
        public IReadOnlyList<ClientLookup> Clients { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class MutableListLookup : LookupBase<Client>
    {
        protected MutableListLookup() { }
        [SerializationConstructor] private MutableListLookup(DomainEntityIdentity<Client> id, List<string> tags) { Id = id; Tags = tags; }
        public List<string> Tags { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class ArrayLookup : LookupBase<Client>
    {
        protected ArrayLookup() { }
        [SerializationConstructor] private ArrayLookup(DomainEntityIdentity<Client> id, string[] tags) { Id = id; Tags = tags; }
        public string[] Tags { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public sealed class MutableBox { public string Value { get; set; } }

    public class MutableClassLookup : LookupBase<Client>
    {
        protected MutableClassLookup() { }
        [SerializationConstructor] private MutableClassLookup(DomainEntityIdentity<Client> id, MutableBox box) { Id = id; Box = box; }
        public MutableBox Box { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class MutableRow : QueryResultItemBase
    {
        protected MutableRow() { }
        [SerializationConstructor] private MutableRow(List<string> tags) { Tags = tags; }
        public List<string> Tags { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    /// <summary>A singleton lookup referring to a row with a mutable property: the row is shared too.</summary>
    public class SettingsWithMutableRow : SingletonLookupBase<TaxSettings>
    {
        protected SettingsWithMutableRow() { }
        [SerializationConstructor] private SettingsWithMutableRow(IReadOnlyList<MutableRow> rows) { Rows = rows; }
        public IReadOnlyList<MutableRow> Rows { get; protected set; }
    }

    /// <summary>A query result referring to the same row is not shared: the row is not checked through it.</summary>
    public class ResultWithMutableRow : QueryResultBase
    {
        protected ResultWithMutableRow() { }
        [SerializationConstructor] private ResultWithMutableRow(List<MutableRow> rows) { Rows = rows; }
        public List<MutableRow> Rows { get; protected set; }
    }

    [SuppressConvention(CarmaRules.ReadOnlyShape, "imported from a legacy service, never cached")]
    public sealed class SuppressedLookup : LookupBase<Client>
    {
        public SuppressedLookup() { }
        public override bool Match(string searchString) => true;
    }

    public class SuppressedMemberLookup : LookupBase<Client>
    {
        protected SuppressedMemberLookup() { }
        [SerializationConstructor] private SuppressedMemberLookup(DomainEntityIdentity<Client> id, string name) { Id = id; Name = name; }
        [SuppressConvention(CarmaRules.ReadOnlyShape, "bound two-way by a legacy grid")] public string Name { get; set; }
        public override bool Match(string searchString) => true;
    }
}
