using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using A5Soft.CARMA.Application.Authorization.Authorizers;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.Background.Events;
using A5Soft.CARMA.Application.Caching;
using A5Soft.CARMA.Application.DataPortal;
using A5Soft.CARMA.Application.Time;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;

namespace A5Soft.CARMA.Application.Tests.Infrastructure
{
    /// <summary>
    /// The identity state for tests: an anonymous identity; <see cref="RaiseIdentityChangedAsync"/> notifies the
    /// subscribers (the client cache) as a real identity change would.
    /// </summary>
    public sealed class FakeAuthentication : IAuthenticationStateProvider
    {
        private readonly List<Func<IdentityChangedEventArgs, Task>> _handlers = new List<Func<IdentityChangedEventArgs, Task>>();

        public CarmaIdentity Identity { get; } = CarmaIdentity.CreateAnonymous();

        public ILogger Logger { get; } = Fake.Of<ILogger>();

        public int EnsureCurrentCalls { get; private set; }

        public int Subscribers => _handlers.Count;

        public Task InitializeAsync(CarmaIdentity identity, bool verified = false, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task EnsureCurrentAsync(CancellationToken cancellationToken = default)
        {
            EnsureCurrentCalls++;
            return Task.CompletedTask;
        }

        public Task NotifyIdentityChangedAsync(CarmaIdentity refreshed) => RaiseIdentityChangedAsync();

        public IDisposable Subscribe(Func<IdentityChangedEventArgs, Task> handler)
        {
            _handlers.Add(handler);
            return new Subscription(() => _handlers.Remove(handler));
        }

        public async Task RaiseIdentityChangedAsync()
        {
            var args = new IdentityChangedEventArgs(Identity, CarmaIdentity.CreateAnonymous());
            foreach (var handler in _handlers.ToArray()) await handler(args);
        }

        private sealed class Subscription : IDisposable
        {
            private readonly Action _dispose;
            public Subscription(Action dispose) { _dispose = dispose; }
            public void Dispose() => _dispose();
        }
    }

    /// <summary>Authorization for tests: everything allowed unless <see cref="Deny"/> is set; records who asked.</summary>
    public sealed class FakeAuthorization : IAuthorizationProvider
    {
        public bool Deny { get; set; }

        public List<Type> Requested { get; } = new List<Type>();

        public IUseCaseAuthorizer GetAuthorizer(Type useCaseType)
        {
            Requested.Add(useCaseType);
            return new Authorizer(this, useCaseType);
        }

        private sealed class Authorizer : IUseCaseAuthorizer
        {
            private readonly FakeAuthorization _owner;
            public Authorizer(FakeAuthorization owner, Type useCaseType) { _owner = owner; UseCaseType = useCaseType; }
            public Type UseCaseType { get; }
            public bool AllowsAnonymous => true;
            public bool AllowsSecondFactorPending => false;
            public bool AllowsAdminOnly => false;
            public IReadOnlyList<A5Soft.CARMA.Application.Authorization.Permission> Permissions { get; }
                = Array.Empty<A5Soft.CARMA.Application.Authorization.Permission>();
            public bool CanInvoke(CarmaIdentity identity) => !_owner.Deny;
            public void EnsureCanInvoke(CarmaIdentity identity)
            {
                if (_owner.Deny) throw new NotAuthorizedException("Not allowed in the test.");
            }
        }
    }

    /// <summary>The app's clock for tests: the time is what the test sets (UTC); the business time zone UTC unless
    /// given.</summary>
    public sealed class TestClock : ClockBase
    {
        public TestClock(TimeZoneInfo businessTimeZone = null) : base(businessTimeZone ?? TimeZoneInfo.Utc) { }

        public DateTime Current { get; set; } = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);

        protected override DateTime GetUtcNow() => Current;
    }

    /// <summary>The default client cache with a clock the test moves.</summary>
    public sealed class ClockedClientCache : DefaultClientCache
    {
        public ClockedClientCache(IAuthenticationStateProvider authentication) : this(authentication, new TestClock()) { }

        private ClockedClientCache(IAuthenticationStateProvider authentication, TestClock clock)
            : base(authentication, clock)
        {
            Clock = clock;
        }

        public TestClock Clock { get; }

        public DateTime Now
        {
            get => Clock.Current;
            set => Clock.Current = value;
        }
    }

    /// <summary>
    /// The application context of a test: fakes for everything, a real (clocked) client cache, the domain's default
    /// metadata and validation providers.
    /// </summary>
    public sealed class TestAppContext : IApplicationContext
    {
        public TestAppContext(bool remote = false)
        {
            Portal = new FakeDataPortal { IsRemote = remote };
            Auth = new FakeAuthentication();
            Authorization = new FakeAuthorization();
            Cache = new ClockedClientCache(Auth);
            MetadataProvider = new DefaultMetadataProvider();
            ValidationProvider = new DefaultValidationEngineProvider(MetadataProvider,
                new ServiceProviderRuleProvider(new NoServices()));
        }

        public FakeDataPortal Portal { get; }
        public FakeAuthentication Auth { get; }
        public FakeAuthorization Authorization { get; }
        public ClockedClientCache Cache { get; }

        public IAuthorizationProvider AuthorizationProvider => Authorization;
        public IClientDataPortal DataPortal => Portal;
        public ILogger Logger => Auth.Logger;
        public IClientCache ClientCache => Cache;
        public IAuthenticationStateProvider Authentication => Auth;
        public ILookupService Lookups { get; set; }
        public IExceptionFactory ExceptionFactory { get; } = Fake.Of<IExceptionFactory>();
        public IAppEventPublisher Events { get; } = Fake.Of<IAppEventPublisher>();
        public IMetadataProvider MetadataProvider { get; }
        public IValidationEngineProvider ValidationProvider { get; }
        public BindingMode BindingMode => BindingMode.WinForms;
        public IClock Clock => Cache.Clock;

        private sealed class NoServices : IServiceProvider
        {
            public object GetService(Type serviceType) => null;
        }
    }
}
