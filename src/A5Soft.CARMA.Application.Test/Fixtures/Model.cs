using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.UseCases.Entities;
using A5Soft.CARMA.Application.UseCases.Queries;
using A5Soft.CARMA.Domain;

namespace A5Soft.CARMA.Application.Tests.Fixtures
{
    #region Domain model

    /// <summary>A domain singleton with child tax rates, which have child brackets.</summary>
    public sealed class TaxSettings : DomainObject<TaxSettings>
    {
        [ChildField(nameof(Rates))] private DomainBindingList<TaxRate> _rates;

        public TaxSettings(IDomainContext context) : base(context) { }

        public DomainBindingList<TaxRate> Rates => _rates;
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

    /// <summary>An entity no use case changes.</summary>
    public sealed class Invoice : DomainEntity<Invoice>
    {
        public Invoice(IDomainContext context) : base(context) { }
    }

    #endregion

    #region Lookups

    public class ClientLookup : LookupBase<Client>
    {
        protected ClientLookup() { }

        [SerializationConstructor]
        private ClientLookup(DomainEntityIdentity<Client> id, string name)
        {
            Id = id;
            Name = name;
        }

        public string Name { get; protected set; }

        public override bool Match(string searchString) => searchString.IsFoundInAny(Name);
    }

    public sealed class ClientLookupMap : ClientLookup
    {
        public ClientLookupMap(string id, string name = "Acme") { Id = id; Name = name; }
    }

    [ClientCacheLifetime(0)]
    public class UncachedClientLookup : LookupBase<Client>
    {
        protected UncachedClientLookup() { }

        [SerializationConstructor]
        private UncachedClientLookup(DomainEntityIdentity<Client> id) { Id = id; }

        public override bool Match(string searchString) => true;
    }

    public sealed class UncachedClientLookupMap : UncachedClientLookup
    {
        public UncachedClientLookupMap(string id) { Id = id; }
    }

    public class ContactLookup : LookupBase<ContactPerson>
    {
        protected ContactLookup() { }

        [SerializationConstructor]
        private ContactLookup(DomainEntityIdentity<ContactPerson> id) { Id = id; }

        public override bool Match(string searchString) => true;
    }

    public sealed class ContactLookupMap : ContactLookup
    {
        public ContactLookupMap(string id) { Id = id; }
    }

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

        public override bool Match(string searchString) => true;
    }

    public sealed class TaxRateLookupMap : TaxRateLookup
    {
        public TaxRateLookupMap(string id, decimal rate) { Id = id; Rate = rate; }
    }

    #endregion

    #region Query results

    public class InvoiceRow : EntityQueryResultItemBase<Invoice>
    {
        // whether CalculateSubtotals ran on this instance (a method, not a property: never serialized)
        private bool _calculated;

        protected InvoiceRow() { }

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

        public override void CalculateSubtotals()
        {
            _calculated = true;
            Vat = System.Math.Round(Total * 0.21m, 2);
        }

        /// <summary>Gets whether <see cref="CalculateSubtotals"/> ran on this instance (to show that reading JSON does not run it).</summary>
        public bool WasCalculated() => _calculated;

        public override bool Match(string searchString) => searchString.IsFoundInAny(Number);
    }

    public sealed class InvoiceRowMap : InvoiceRow
    {
        public InvoiceRowMap(string id, string number = "N1", decimal total = 100m)
        {
            Id = id;
            Number = number;
            Total = total;
            CalculateSubtotals();
        }
    }

    public class InvoiceSummary : QueryResultBase
    {
        protected InvoiceSummary() { }

        [SerializationConstructor]
        private InvoiceSummary(int count) { Count = count; }

        public int Count { get; protected set; }
    }

    public sealed class InvoiceSummaryMap : InvoiceSummary
    {
        public InvoiceSummaryMap(int count) { Count = count; }
    }

    /// <summary>A singleton lookup with its own lifetime.</summary>
    [ClientCacheLifetime(15)]
    public class TaxSettingsView : SingletonLookupBase<TaxSettings>
    {
        protected TaxSettingsView() { }

        [SerializationConstructor]
        private TaxSettingsView(IReadOnlyList<string> codes, ImmutableArray<TaxRateLookup> rates)
        {
            Codes = codes;
            Rates = rates;
        }

        public IReadOnlyList<string> Codes { get; protected set; }
        public ImmutableArray<TaxRateLookup> Rates { get; protected set; }
    }

    public sealed class TaxSettingsViewMap : TaxSettingsView
    {
        public TaxSettingsViewMap(params string[] codes)
        {
            Codes = codes.ToList().AsReadOnly();
            Rates = ImmutableArray.Create<TaxRateLookup>(new TaxRateLookupMap("r1", 21m), new TaxRateLookupMap("r2", 9m));
        }
    }

    /// <summary>A singleton lookup without a lifetime of its own (the cache's default).</summary>
    public class PlainTaxView : SingletonLookupBase<TaxSettings>
    {
        protected PlainTaxView() { }

        [SerializationConstructor]
        private PlainTaxView(string code) { Code = code; }

        public string Code { get; protected set; }
    }

    public sealed class PlainTaxViewMap : PlainTaxView
    {
        public PlainTaxViewMap(string code) { Code = code; }
    }

    #endregion

    #region Lookup requesters (for the lookup service)

    [UseCase(ServiceLifetime.Transient, typeof(ClientLookup), typeof(UncachedClientLookup))]
    public interface IEditInvoice : IAuthorizedUseCase { }

    public sealed class EditInvoice : IEditInvoice
    {
        public bool CanInvoke(bool throwOnNotAuthorized = false) => true;
    }

    [UseCase(ServiceLifetime.Transient, typeof(ContactLookup))]
    public interface IListContacts : IAuthorizedUseCase { }

    public sealed class ListContacts : IListContacts
    {
        public bool CanInvoke(bool throwOnNotAuthorized = false) => true;
    }

    public interface IUnmarked : IAuthorizedUseCase { }

    public sealed class UnmarkedRequester : IUnmarked
    {
        public bool CanInvoke(bool throwOnNotAuthorized = false) => true;
    }

    public sealed class NotAUseCase { }

    #endregion

    #region Services and use cases

    /// <summary>The app's lookup service: lists set by the test, per lookup type.</summary>
    public sealed class TestLookupService : GenericLookupService
    {
        public TestLookupService(Infrastructure.TestAppContext context)
            : base(context.Auth, context.Authorization, context.Portal, context.ExceptionFactory, context.Cache) { }

        public Func<Type, IEnumerable<object>> Items { get; set; } = type => Enumerable.Empty<object>();

        public int Fetches { get; private set; }

        protected override Task<IEnumerable<TLookup>> DoFetchAsync<TLookup, TEntity>(CancellationToken ct)
        {
            Fetches++;
            return Task.FromResult(Items(typeof(TLookup))?.Cast<TLookup>());
        }
    }

    [UseCase]
    public interface IGetTaxSettingsView : IAuthorizedUseCase
    {
        [RemoteMethod]
        Task<TaxSettingsView> FetchAsync(CancellationToken cancellationToken = default);
    }

    public sealed class GetTaxSettingsView
        : SingletonLookupUseCaseBase<IApplicationContext, CarmaIdentity, TaxSettings, TaxSettingsView>, IGetTaxSettingsView
    {
        public GetTaxSettingsView(IApplicationContext context) : base(context) { }

        public Func<TaxSettingsView> Result { get; set; } = () => new TaxSettingsViewMap("A");

        public int Fetches { get; private set; }

        protected override Task<TaxSettingsView> DoFetchAsync(CancellationToken cancellationToken)
        {
            Fetches++;
            return Task.FromResult(Result());
        }
    }

    [UseCase]
    public interface IGetPlainTaxView : IAuthorizedUseCase
    {
        [RemoteMethod]
        Task<PlainTaxView> FetchAsync(CancellationToken cancellationToken = default);
    }

    public sealed class GetPlainTaxView
        : SingletonLookupUseCaseBase<IApplicationContext, CarmaIdentity, TaxSettings, PlainTaxView>, IGetPlainTaxView
    {
        public GetPlainTaxView(IApplicationContext context) : base(context) { }

        protected override Task<PlainTaxView> DoFetchAsync(CancellationToken cancellationToken)
            => Task.FromResult<PlainTaxView>(new PlainTaxViewMap("A"));
    }

    [UseCase]
    public interface IGetSummary : IAuthorizedUseCase
    {
        [RemoteMethod]
        Task<InvoiceSummary> QueryAsync(CancellationToken cancellationToken = default);
    }

    public sealed class GetSummary : QueryUseCaseBase<IApplicationContext, CarmaIdentity, InvoiceSummary>, IGetSummary
    {
        public GetSummary(IApplicationContext context) : base(context) { }

        public Func<InvoiceSummary> Result { get; set; } = () => new InvoiceSummaryMap(1);

        protected override Task<InvoiceSummary> DoQueryAsync(CancellationToken cancellationToken) => Task.FromResult(Result());
    }

    [UseCase]
    public interface IFindSummary : IAuthorizedUseCase
    {
        [RemoteMethod]
        Task<InvoiceSummary> QueryAsync(string criteria, CancellationToken cancellationToken = default);
    }

    public sealed class FindSummary : QueryWithCriteriaUseCaseBase<IApplicationContext, CarmaIdentity, string, InvoiceSummary>,
        IFindSummary
    {
        public FindSummary(IApplicationContext context) : base(context) { }

        public Func<InvoiceSummary> Result { get; set; } = () => new InvoiceSummaryMap(1);

        protected override Task<InvoiceSummary> DoQueryAsync(string criteria, CancellationToken cancellationToken)
            => Task.FromResult(Result());
    }

    [UseCase]
    public interface IListInvoices : IAuthorizedUseCase
    {
        [RemoteMethod]
        Task<List<InvoiceRow>> QueryAsync(CancellationToken cancellationToken = default);
    }

    public sealed class ListInvoices : QueryListUseCaseBase<IApplicationContext, CarmaIdentity, InvoiceRow>, IListInvoices
    {
        public ListInvoices(IApplicationContext context) : base(context) { }

        public Func<List<InvoiceRow>> Result { get; set; } = () => new List<InvoiceRow> { new InvoiceRowMap("i1") };

        protected override Task<List<InvoiceRow>> DoQueryAsync(CancellationToken cancellationToken) => Task.FromResult(Result());
    }

    [UseCase]
    public interface IFindInvoices : IAuthorizedUseCase
    {
        [RemoteMethod]
        Task<List<InvoiceRow>> QueryAsync(string criteria, CancellationToken cancellationToken = default);
    }

    public sealed class FindInvoices : QueryListWithCriteriaUseCaseBase<IApplicationContext, CarmaIdentity, string, InvoiceRow>,
        IFindInvoices
    {
        public FindInvoices(IApplicationContext context) : base(context) { }

        public Func<List<InvoiceRow>> Result { get; set; } = () => new List<InvoiceRow> { new InvoiceRowMap("i1") };

        protected override Task<List<InvoiceRow>> DoQueryAsync(string criteria, CancellationToken cancellationToken)
            => Task.FromResult(Result());
    }

    [UseCase]
    public interface ICreateClient : IAuthorizedUseCase
    {
        [RemoteMethod]
        Task<Client> CreateAsync(Client entity);
    }

    public sealed class CreateClient : CreateEntityUseCaseBase<IApplicationContext, CarmaIdentity, Client>, ICreateClient
    {
        public CreateClient(IApplicationContext context) : base(context) { }

        protected override Task<Client> DoCreateAsync(Client untrusted) => Task.FromResult(untrusted);
    }

    [UseCase]
    public interface IUpdateClient : IAuthorizedUseCase
    {
        [RemoteMethod]
        Task<Client> UpdateAsync(Client entity);
    }

    public sealed class UpdateClient : UpdateEntityUseCaseBase<IApplicationContext, CarmaIdentity, Client>, IUpdateClient
    {
        public UpdateClient(IApplicationContext context) : base(context) { }

        protected override Task<Client> FetchPersistedAsync(DomainEntityIdentity<Client> id) => Task.FromResult<Client>(null);
        protected override void Merge(Client persisted, Client untrusted) { }
        protected override Task<Client> DoUpdateAsync(Client merged) => Task.FromResult(merged);
    }

    [UseCase]
    public interface IDeleteClient : IAuthorizedUseCase
    {
        [RemoteMethod]
        Task DeleteAsync(DomainEntityIdentity<Client> id);
    }

    public sealed class DeleteClient : DeleteEntityUseCaseBase<IApplicationContext, CarmaIdentity, Client>, IDeleteClient
    {
        public DeleteClient(IApplicationContext context) : base(context) { }

        protected override Task DoDeleteAsync(DomainEntityIdentity<Client> id) => Task.CompletedTask;
    }

    [UseCase]
    public interface IUpdateTaxSettings : IAuthorizedUseCase
    {
        [RemoteMethod]
        Task<TaxSettings> UpdateAsync(TaxSettings singleton);
    }

    public sealed class UpdateTaxSettings : UpdateSingletonUseCaseBase<IApplicationContext, CarmaIdentity, TaxSettings>,
        IUpdateTaxSettings
    {
        public UpdateTaxSettings(IApplicationContext context) : base(context) { }

        protected override Task<TaxSettings> FetchPersistedAsync() => Task.FromResult(new TaxSettings(Context));
        protected override void Merge(TaxSettings persisted, TaxSettings untrusted) { }
        protected override Task<TaxSettings> DoUpdateAsync(TaxSettings merged) => Task.FromResult(merged);
    }

    /// <summary>Drops one more value, calling the base (A14: fine).</summary>
    public sealed class UpdateClientWithExtra : UpdateEntityUseCaseBase<IApplicationContext, CarmaIdentity, Client>, IUpdateClient
    {
        public UpdateClientWithExtra(IApplicationContext context) : base(context) { }

        protected override Task<Client> FetchPersistedAsync(DomainEntityIdentity<Client> id) => Task.FromResult<Client>(null);
        protected override void Merge(Client persisted, Client untrusted) { }
        protected override Task<Client> DoUpdateAsync(Client merged) => Task.FromResult(merged);

        protected override void InvalidateClientCache()
        {
            base.InvalidateClientCache();
            Context.ClientCache.Invalidate(typeof(InvoiceSummary));
        }
    }

    /// <summary>Drops one value only, without the base (A14: a warning).</summary>
    public sealed class UpdateClientNoBase : UpdateEntityUseCaseBase<IApplicationContext, CarmaIdentity, Client>, IUpdateClient
    {
        public UpdateClientNoBase(IApplicationContext context) : base(context) { }

        protected override Task<Client> FetchPersistedAsync(DomainEntityIdentity<Client> id) => Task.FromResult<Client>(null);
        protected override void Merge(Client persisted, Client untrusted) { }
        protected override Task<Client> DoUpdateAsync(Client merged) => Task.FromResult(merged);

        protected override void InvalidateClientCache()
        {
            Context.ClientCache.Invalidate(typeof(InvoiceSummary));
        }
    }

    /// <summary>The same with an expression body (A14: a warning).</summary>
    public sealed class DeleteClientNoBase : DeleteEntityUseCaseBase<IApplicationContext, CarmaIdentity, Client>, IDeleteClient
    {
        public DeleteClientNoBase(IApplicationContext context) : base(context) { }

        protected override Task DoDeleteAsync(DomainEntityIdentity<Client> id) => Task.CompletedTask;

        protected override void InvalidateClientCache() => Context.ClientCache.Invalidate(typeof(InvoiceSummary));
    }

    #endregion
}
