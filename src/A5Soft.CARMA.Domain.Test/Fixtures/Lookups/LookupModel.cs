using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace A5Soft.CARMA.Domain.Tests.Fixtures.Lookups
{
    // The domain model the lookups refer to. Only the child fields' declarations matter (GetChildEntityTypes reads
    // them); the objects are never created.

    /// <summary>A domain singleton: tax rates (with brackets) and an extras object that is no entity.</summary>
    public sealed class TaxSettings : DomainObject<TaxSettings>
    {
        [ChildField(nameof(Rates))] private DomainBindingList<TaxRate> _rates;
        [ChildField(nameof(Extras))] private TaxExtras _extras;

        public TaxSettings(IDomainContext context) : base(context) { }

        public DomainBindingList<TaxRate> Rates => _rates;
        public TaxExtras Extras => _extras;
    }

    /// <summary>A child object that is no entity, with child entities of its own (and a second path to TaxRate).</summary>
    public sealed class TaxExtras : DomainObject<TaxExtras>
    {
        [ChildField(nameof(Notes))] private DomainBindingList<TaxNote> _notes;
        [ChildField(nameof(SpecialRates))] private DomainBindingList<TaxRate> _specialRates;

        public TaxExtras(IDomainContext context) : base(context) { }

        public DomainBindingList<TaxNote> Notes => _notes;
        public DomainBindingList<TaxRate> SpecialRates => _specialRates;
    }

    public sealed class TaxRate : DomainEntity<TaxRate>
    {
        [ChildField(nameof(Brackets))] private DomainBindingList<TaxBracket> _brackets;

        public TaxRate(IDomainContext context) : base(context) { }

        public DomainBindingList<TaxBracket> Brackets => _brackets;
    }

    public sealed class TaxBracket : DomainEntity<TaxBracket>
    {
        public TaxBracket(IDomainContext context) : base(context) { }
    }

    public sealed class TaxNote : DomainEntity<TaxNote>
    {
        public TaxNote(IDomainContext context) : base(context) { }
    }

    /// <summary>A root entity with child contacts.</summary>
    public sealed class Client : DomainEntity<Client>
    {
        [ChildField(nameof(Contacts))] private DomainBindingList<ContactPerson> _contacts;

        public Client(IDomainContext context) : base(context) { }

        public DomainBindingList<ContactPerson> Contacts => _contacts;
    }

    public sealed class ContactPerson : DomainEntity<ContactPerson>
    {
        public ContactPerson(IDomainContext context) : base(context) { }
    }

    /// <summary>An entity whose children are of its own type (a tree).</summary>
    public sealed class Category : DomainEntity<Category>
    {
        [ChildField(nameof(Subcategories))] private DomainBindingList<Category> _subcategories;

        public Category(IDomainContext context) : base(context) { }

        public DomainBindingList<Category> Subcategories => _subcategories;
    }

    /// <summary>An entity with no children.</summary>
    public sealed class Invoice : DomainEntity<Invoice>
    {
        public Invoice(IDomainContext context) : base(context) { }
    }

    #region Lookups

    public class ClientLookup : LookupBase<Client>
    {
        protected ClientLookup() { }

        [SerializationConstructor]
        private ClientLookup(DomainEntityIdentity<Client> id, string name, string code)
        {
            Id = id;
            Name = name;
            Code = code;
        }

        public string Name { get; protected set; }
        public string Code { get; protected set; }

        public override bool Match(string searchString) => searchString.IsFoundInAny(Name, Code);
    }

    /// <summary>The repository's derived class of <see cref="ClientLookup"/>.</summary>
    public sealed class ClientLookupMap : ClientLookup
    {
        public ClientLookupMap(string id, string name = "Acme", string code = "A1")
        {
            Id = id;
            Name = name;
            Code = code;
        }
    }

    /// <summary>A second lookup of the same entity (cross-type equality).</summary>
    public class ClientCodeLookup : LookupBase<Client>
    {
        protected ClientCodeLookup() { }

        [SerializationConstructor]
        private ClientCodeLookup(DomainEntityIdentity<Client> id, string code)
        {
            Id = id;
            Code = code;
        }

        public string Code { get; protected set; }

        public override bool Match(string searchString) => searchString.IsFoundInAny(Code);
    }

    public sealed class ClientCodeLookupMap : ClientCodeLookup
    {
        public ClientCodeLookupMap(string id) { Id = id; Code = id; }
    }

    /// <summary>A lookup over a child entity (the tax rates of the settings).</summary>
    public class TaxRateLookup : LookupBase<TaxRate>
    {
        protected TaxRateLookup() { }

        [SerializationConstructor]
        private TaxRateLookup(DomainEntityIdentity<TaxRate> id, decimal rate)
        {
            Id = id;
            Rate = rate;
        }

        public decimal Rate { get; protected set; }

        public override bool Match(string searchString) => searchString.IsFoundInAny(Rate.ToString());
    }

    public sealed class TaxRateLookupMap : TaxRateLookup
    {
        public TaxRateLookupMap(string id, decimal rate) { Id = id; Rate = rate; }
    }

    public class ContactLookup : LookupBase<ContactPerson>
    {
        protected ContactLookup() { }

        [SerializationConstructor]
        private ContactLookup(DomainEntityIdentity<ContactPerson> id, string name)
        {
            Id = id;
            Name = name;
        }

        public string Name { get; protected set; }

        public override bool Match(string searchString) => searchString.IsFoundInAny(Name);
    }

    /// <summary>A lookup holding the lookups of its entity's children, a row and a foreign key (all allowed).</summary>
    public class ClientWithContactsLookup : LookupBase<Client>
    {
        protected ClientWithContactsLookup() { }

        [SerializationConstructor]
        private ClientWithContactsLookup(DomainEntityIdentity<Client> id, IReadOnlyList<ContactLookup> contacts,
            DomainEntityIdentity<Category> categoryId, InvoiceRow lastInvoice)
        {
            Id = id;
            Contacts = contacts;
            CategoryId = categoryId;
            LastInvoice = lastInvoice;
        }

        public IReadOnlyList<ContactLookup> Contacts { get; protected set; }
        public DomainEntityIdentity<Category> CategoryId { get; protected set; }
        public InvoiceRow LastInvoice { get; protected set; }

        // a helper, not a value of the lookup
        private string Normalized => Id?.Key.ToUpperInvariant();

        public override bool Match(string searchString) => searchString.IsFoundInAny(Normalized);
    }

    /// <summary>A lookup type that implements ILookup without deriving from LookupBase.</summary>
    public sealed class LooseLookup : ILookup<Client>
    {
        public DomainEntityIdentity<Client> Id => null;
        public Type DomainEntityType => typeof(Client);
        public string DomainEntityKey => string.Empty;
        public bool Match(string searchString) => true;
    }

    [ClientCacheLifetime(5)]
    public class CachedLookup : LookupBase<Client>
    {
        protected CachedLookup() { }

        [SerializationConstructor]
        private CachedLookup(DomainEntityIdentity<Client> id) { Id = id; }

        public override bool Match(string searchString) => true;
    }

    public sealed class CachedLookupMap : CachedLookup
    {
        public CachedLookupMap(string id) { Id = id; }
    }

    [ClientCacheLifetime(0)]
    public class UncachedLookup : LookupBase<Client>
    {
        protected UncachedLookup() { }

        [SerializationConstructor]
        private UncachedLookup(DomainEntityIdentity<Client> id) { Id = id; }

        public override bool Match(string searchString) => true;
    }

    #endregion

    #region Query results

    /// <summary>A row with a value from the database, a stored calculated value and a runtime-calculated one.</summary>
    public class InvoiceRow : EntityQueryResultItemBase<Invoice>
    {
        protected InvoiceRow() { }

        protected InvoiceRow(DomainEntityIdentity<Invoice> id) : base(id) { }

        [SerializationConstructor]
        private InvoiceRow(DomainEntityIdentity<Invoice> id, string number, decimal total, decimal vat) : base(id)
        {
            Number = number;
            Total = total;
            Vat = vat;
        }

        public string Number { get; protected set; }
        public decimal Total { get; protected set; }
        public decimal Vat { get; private set; }
        public decimal Gross => Total + Vat;

        public override void CalculateSubtotals() => Vat = System.Math.Round(Total * 0.21m, 2);

        public override bool Match(string searchString) => searchString.IsFoundInAny(Number);
    }

    public sealed class InvoiceRowMap : InvoiceRow
    {
        public InvoiceRowMap(string id, string number, decimal total) : base(new DomainEntityIdentity<Invoice>(id))
        {
            Number = number;
            Total = total;
            CalculateSubtotals();
        }
    }

    /// <summary>A single result over the rows.</summary>
    public class InvoiceSummary : QueryResultBase
    {
        protected InvoiceSummary() { }

        [SerializationConstructor]
        private InvoiceSummary(int count, decimal total, decimal average)
        {
            Count = count;
            Total = total;
            Average = average;
        }

        public int Count { get; protected set; }
        public decimal Total { get; protected set; }
        public decimal Average { get; private set; }

        public override void CalculateSubtotals() => Average = Count == 0 ? 0m : System.Math.Round(Total / Count, 2);
    }

    public sealed class InvoiceSummaryMap : InvoiceSummary
    {
        public InvoiceSummaryMap(int count, decimal total)
        {
            Count = count;
            Total = total;
        }
    }

    public class InvoiceDetails : EntityQueryResultBase<Invoice>
    {
        protected InvoiceDetails() { }

        protected InvoiceDetails(DomainEntityIdentity<Invoice> id) : base(id) { }

        [SerializationConstructor]
        private InvoiceDetails(DomainEntityIdentity<Invoice> id, string number) : base(id) { Number = number; }

        public string Number { get; protected set; }
    }

    public sealed class InvoiceDetailsMap : InvoiceDetails
    {
        public InvoiceDetailsMap(string id) : base(new DomainEntityIdentity<Invoice>(id)) { Number = "N" + id; }
    }

    /// <summary>A singleton lookup: shared values only.</summary>
    public class TaxSettingsView : SingletonLookupBase<TaxSettings>
    {
        protected TaxSettingsView() { }

        [SerializationConstructor]
        private TaxSettingsView(IReadOnlyList<string> codes, ImmutableArray<TaxRateLookup> rates,
            IReadOnlyDictionary<string, decimal> limits)
        {
            Codes = codes;
            Rates = rates;
            Limits = limits;
        }

        public IReadOnlyList<string> Codes { get; protected set; }
        public ImmutableArray<TaxRateLookup> Rates { get; protected set; }
        public IReadOnlyDictionary<string, decimal> Limits { get; protected set; }
    }

    #endregion
}
