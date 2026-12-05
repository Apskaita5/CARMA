using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.UseCases.Queries;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Tests.Fixtures.Conventions
{
    // The subjects of the convention tests: each test asserts only on its own rule and subject type.

    public enum Shade { None = 0, Light = 1, Dark = 2, Black = 3 }

    #region Carma.ClientCaching

    [ClientCacheLifetime(5)]
    public class CachedRow : QueryResultItemBase
    {
        protected CachedRow() { }
        [SerializationConstructor] private CachedRow(string a) { A = a; }
        public string A { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    [ClientCacheLifetime(5)]
    public class CachedSummary : QueryResultBase
    {
        protected CachedSummary() { }
        [SerializationConstructor] private CachedSummary(int count) { Count = count; }
        public int Count { get; protected set; }
    }

    [ClientCacheLifetime(5)]
    public sealed class CachedDomainObject : DomainObject<CachedDomainObject>
    {
        public CachedDomainObject(IDomainContext context) : base(context) { }
    }

    [UseCase]
    public interface IQueryTaxViewAsQuery : IAuthorizedUseCase { }

    /// <summary>A singleton lookup fetched as a query (A9: an error).</summary>
    public sealed class QueryTaxViewAsQuery : QueryUseCaseBase<IApplicationContext, CarmaIdentity, TaxSettingsView>,
        IQueryTaxViewAsQuery
    {
        public QueryTaxViewAsQuery(IApplicationContext context) : base(context) { }
        protected override Task<TaxSettingsView> DoQueryAsync(CancellationToken cancellationToken) => Task.FromResult<TaxSettingsView>(null);
    }

    [UseCase]
    public interface IFindTaxViewAsQuery : IAuthorizedUseCase { }

    public sealed class FindTaxViewAsQuery : QueryWithCriteriaUseCaseBase<IApplicationContext, CarmaIdentity, string, TaxSettingsView>,
        IFindTaxViewAsQuery
    {
        public FindTaxViewAsQuery(IApplicationContext context) : base(context) { }
        protected override Task<TaxSettingsView> DoQueryAsync(string criteria, CancellationToken cancellationToken)
            => Task.FromResult<TaxSettingsView>(null);
    }

    /// <summary>A singleton no use case updates.</summary>
    public sealed class OrphanSettings : DomainObject<OrphanSettings>
    {
        public OrphanSettings(IDomainContext context) : base(context) { }
    }

    public class OrphanSettingsView : SingletonLookupBase<OrphanSettings>
    {
        protected OrphanSettingsView() { }
        [SerializationConstructor] private OrphanSettingsView(string code) { Code = code; }
        public string Code { get; protected set; }
    }

    /// <summary>A lookup of an entity no use case changes (A13: a warning).</summary>
    public class InvoiceLookup : LookupBase<Invoice>
    {
        protected InvoiceLookup() { }
        [SerializationConstructor] private InvoiceLookup(DomainEntityIdentity<Invoice> id) { Id = id; }
        public override bool Match(string searchString) => true;
    }

    public sealed class InvoiceLookupMap : InvoiceLookup
    {
        public InvoiceLookupMap(string id) { Id = id; }
    }

    [ClientCacheLifetime(0)]
    public class UncachedInvoiceLookup : LookupBase<Invoice>
    {
        protected UncachedInvoiceLookup() { }
        [SerializationConstructor] private UncachedInvoiceLookup(DomainEntityIdentity<Invoice> id) { Id = id; }
        public override bool Match(string searchString) => true;
    }

    #endregion

    #region Carma.LookupDeclared

    [UseCase(ServiceLifetime.Transient, typeof(ClientLookup))]
    public interface IClientLookupUser : IAuthorizedUseCase { }

    public sealed class DeclaredFetcher : AuthorizedUseCaseBase<IApplicationContext, CarmaIdentity>, IClientLookupUser
    {
        public DeclaredFetcher(IApplicationContext context) : base(context) { }
        public Task LoadAsync() => FetchLookupAsync<ClientLookup, Client>();
    }

    public sealed class SyncUndeclared : AuthorizedUseCaseBase<IApplicationContext, CarmaIdentity>, IClientLookupUser
    {
        public SyncUndeclared(IApplicationContext context) : base(context) { }
        public Task LoadAsync() => Task.WhenAll(FetchLookupAsync<ClientLookup, Client>(), FetchLookupAsync<ContactLookup, ContactPerson>());
    }

    public sealed class AsyncUndeclared : AuthorizedUseCaseBase<IApplicationContext, CarmaIdentity>, IClientLookupUser
    {
        public AsyncUndeclared(IApplicationContext context) : base(context) { }

        public async Task<int> LoadAsync()
        {
            var clients = await FetchLookupAsync<ClientLookup, Client>();
            var contacts = await FetchLookupAsync<ContactLookup, ContactPerson>();
            return clients.Count + contacts.Count;
        }
    }

    public sealed class LambdaUndeclared : AuthorizedUseCaseBase<IApplicationContext, CarmaIdentity>, IClientLookupUser
    {
        public LambdaUndeclared(IApplicationContext context) : base(context) { }

        public Task LoadAsync()
        {
            Func<Task> contacts = () => FetchLookupAsync<ContactLookup, ContactPerson>();
            return Task.WhenAll(FetchLookupAsync<ClientLookup, Client>(), contacts());
        }
    }

    public sealed class LocalFunctionUndeclared : AuthorizedUseCaseBase<IApplicationContext, CarmaIdentity>, IClientLookupUser
    {
        public LocalFunctionUndeclared(IApplicationContext context) : base(context) { }

        public Task LoadAsync()
        {
            return Task.WhenAll(FetchLookupAsync<ClientLookup, Client>(), Contacts());

            Task Contacts() => FetchLookupAsync<ContactLookup, ContactPerson>();
        }
    }

    /// <summary>An app-level base class fetching a concrete lookup for every derived use case.</summary>
    public abstract class ContactAwareUseCaseBase : AuthorizedUseCaseBase<IApplicationContext, CarmaIdentity>
    {
        protected ContactAwareUseCaseBase(IApplicationContext context) : base(context) { }
        protected Task LoadContactsAsync() => FetchLookupAsync<ContactLookup, ContactPerson>();
    }

    public sealed class DerivedFromContactAware : ContactAwareUseCaseBase, IClientLookupUser
    {
        public DerivedFromContactAware(IApplicationContext context) : base(context) { }
        public Task LoadAsync() => Task.WhenAll(FetchLookupAsync<ClientLookup, Client>(), LoadContactsAsync());
    }

    /// <summary>Fetches through a generic helper: which lookup it is cannot be known.</summary>
    public sealed class GenericHelperFetcher : AuthorizedUseCaseBase<IApplicationContext, CarmaIdentity>, IClientLookupUser
    {
        public GenericHelperFetcher(IApplicationContext context) : base(context) { }

        public Task LoadAsync() => GetAsync<ContactLookup, ContactPerson>();

        private Task<LookupCache<TEntity, TLookup>> GetAsync<TLookup, TEntity>()
            where TLookup : LookupBase<TEntity>
            where TEntity : class, IDomainEntity<TEntity>
            => FetchLookupAsync<TLookup, TEntity>();
    }

    public sealed class NeverFetches : AuthorizedUseCaseBase<IApplicationContext, CarmaIdentity>, IClientLookupUser
    {
        public NeverFetches(IApplicationContext context) : base(context) { }
    }

    public sealed class NoUseCaseInterface : AuthorizedUseCaseBase<IApplicationContext, CarmaIdentity>
    {
        public NoUseCaseInterface(IApplicationContext context) : base(context) { }
        public Task LoadAsync() => FetchLookupAsync<ContactLookup, ContactPerson>();
    }

    public sealed class OpenGenericFetcher<T> : AuthorizedUseCaseBase<IApplicationContext, CarmaIdentity>, IClientLookupUser
    {
        public OpenGenericFetcher(IApplicationContext context) : base(context) { }
        public Task LoadAsync() => FetchLookupAsync<ContactLookup, ContactPerson>();
    }

    [SuppressConvention(CarmaRules.LookupDeclared, "the contacts are declared by a plugin's use case")]
    public sealed class SuppressedUndeclared : AuthorizedUseCaseBase<IApplicationContext, CarmaIdentity>, IClientLookupUser
    {
        public SuppressedUndeclared(IApplicationContext context) : base(context) { }
        public Task LoadAsync() => Task.WhenAll(FetchLookupAsync<ClientLookup, Client>(), FetchLookupAsync<ContactLookup, ContactPerson>());
    }

    #endregion

    #region Carma.ReadOnlyRoundTrip

    public class SwappedLookup : LookupBase<Invoice>
    {
        protected SwappedLookup() { }

        [SerializationConstructor]
        private SwappedLookup(DomainEntityIdentity<Invoice> id, string name, string code)
        {
            Id = id;
            Name = code;
            Code = name;
        }

        public string Name { get; protected set; }
        public string Code { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class UnassignedRow : QueryResultItemBase
    {
        protected UnassignedRow() { }
        [SerializationConstructor] private UnassignedRow(string name, int quantity) { Name = name; }
        public string Name { get; protected set; }
        public int Quantity { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class EnumSwapRow : QueryResultItemBase
    {
        protected EnumSwapRow() { }
        [SerializationConstructor] private EnumSwapRow(Shade front, Shade back) { Front = back; Back = front; }
        public Shade Front { get; protected set; }
        public Shade Back { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class BoolSwapRow : QueryResultItemBase
    {
        protected BoolSwapRow() { }
        [SerializationConstructor] private BoolSwapRow(bool isPaid, bool isSent) { IsPaid = isSent; IsSent = isPaid; }
        public bool IsPaid { get; protected set; }
        public bool IsSent { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    /// <summary>Built by a registered sample factory: its constructor is not checked, but the round trip runs.</summary>
    public class FactorySampledRow : QueryResultItemBase
    {
        protected FactorySampledRow() { }
        [SerializationConstructor] private FactorySampledRow(string name, int quantity) { Name = name; }
        public string Name { get; protected set; }
        public int Quantity { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public sealed class FactorySampledRowMap : FactorySampledRow
    {
        public FactorySampledRowMap() { Name = "sample"; Quantity = 7; }
    }

    public class ThrowingCtorRow : QueryResultItemBase
    {
        protected ThrowingCtorRow() { }

        [SerializationConstructor]
        private ThrowingCtorRow(string code)
        {
            if (code?.Length != 2) throw new ArgumentException("A code has two letters.", nameof(code));
            Code = code;
        }

        public string Code { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class InterfaceParamRow : QueryResultItemBase
    {
        protected InterfaceParamRow() { }
        [SerializationConstructor] private InterfaceParamRow(IComparable key) { Key = key; }
        public IComparable Key { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class MissingStoredRow : QueryResultItemBase
    {
        protected MissingStoredRow() { }
        [SerializationConstructor] private MissingStoredRow(string a) { A = a; }
        public string A { get; protected set; }
        public string B { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class ImmutableCollectionsView : SingletonLookupBase<TaxSettings>
    {
        protected ImmutableCollectionsView() { }

        [SerializationConstructor]
        private ImmutableCollectionsView(ImmutableArray<string> codes, ImmutableList<int> numbers,
            IImmutableList<string> names, ImmutableHashSet<string> tags)
        {
            Codes = codes;
            Numbers = numbers;
            Names = names;
            Tags = tags;
        }

        public ImmutableArray<string> Codes { get; protected set; }
        public ImmutableList<int> Numbers { get; protected set; }
        public IImmutableList<string> Names { get; protected set; }
        public ImmutableHashSet<string> Tags { get; protected set; }
    }

    #endregion

    #region Carma.LookupShape

    [UseCase(ServiceLifetime.Transient, typeof(ObjectPropertyLookup), typeof(NoCtorShapeLookup))]
    public interface IShapeLookupUser : IAuthorizedUseCase { }

    public class ObjectPropertyLookup : LookupBase<Invoice>
    {
        protected ObjectPropertyLookup() { }
        [SerializationConstructor] private ObjectPropertyLookup(DomainEntityIdentity<Invoice> id, object tag) { Id = id; Tag = tag; }
        public object Tag { get; protected set; }
        public override bool Match(string searchString) => true;
    }

    public class NoCtorShapeLookup : LookupBase<Invoice>
    {
        protected NoCtorShapeLookup() { }
        public override bool Match(string searchString) => true;
    }

    #endregion

    #region Carma.DtoRoundTrip (the sample generator moved: regression)

    public sealed class Ticket : DomainEntity<Ticket, Ticket.Dto>
    {
        private Shade _front;
        private Shade _back;
        private string _title;

        public Ticket(IDomainContext context) : base(context) { }

        public Ticket(Dto dto, IDomainContext context) : base(dto, context)
        {
            _front = dto.Front;
            _back = dto.Back;
            _title = dto.Title;
        }

        public Shade Front { get => _front; set => SetEnumPropertyValue(ref _front, value); }
        public Shade Back { get => _back; set => SetEnumPropertyValue(ref _back, value); }
        public string Title { get => _title; set => SetPropertyValue(ref _title, value); }

        public override Dto ToDto() => new Dto(this);

        [Serializable]
        public sealed class Dto : DomainEntityDto<Ticket>
        {
            public Dto() { }

            public Dto(Ticket entity) : base(entity)
            {
                Front = entity._front;
                Back = entity._back;
                Title = entity._title;
            }

            public Shade Front { get; set; }
            public Shade Back { get; set; }
            public string Title { get; set; }

            public override Ticket ToEntity(IDomainContext context) => new Ticket(this, context);
        }
    }

    #endregion
}
