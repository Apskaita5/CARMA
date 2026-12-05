using System;
using System.Linq;
using System.Threading.Tasks;
using A5Soft.CARMA.Application.Authorization.Authorizers;
using A5Soft.CARMA.Application.Tests.Fixtures;
using A5Soft.CARMA.Application.Tests.Infrastructure;
using A5Soft.CARMA.Domain;
using Xunit;

namespace A5Soft.CARMA.Application.Tests
{
    public class LookupServiceTests
    {
        private static (TestAppContext Context, TestLookupService Service) Create(bool remote)
        {
            var context = new TestAppContext(remote);
            var service = new TestLookupService(context)
            {
                Items = type => type == typeof(ClientLookup)
                    ? new object[] { new ClientLookupMap("c1"), new ClientLookupMap("c2") }
                    : type == typeof(UncachedClientLookup) ? new object[] { new UncachedClientLookupMap("c1") }
                    : new object[] { new ContactLookupMap("p1") }
            };
            context.Portal.Respond = call => new LookupCache<Client, ClientLookup>(new ClientLookup[] { new ClientLookupMap("r1") });
            return (context, service);
        }

        [Fact]
        public async Task Local_DeclaredAndAuthorized_TheItemsAsACache()
        {
            var (context, service) = Create(false);

            var result = await service.FetchAsync<ClientLookup, Client>(typeof(EditInvoice));

            Assert.Equal(new[] { "c1", "c2" }, result.Select(l => l.Id.Key));
            Assert.Equal(new[] { typeof(EditInvoice) }, context.Authorization.Requested);
            Assert.Equal(1, context.Auth.EnsureCurrentCalls);
            Assert.Empty(context.Portal.Calls);
            Assert.False(context.Cache.TryGet(typeof(ClientLookup), out LookupCache<Client, ClientLookup> _));
        }

        [Fact]
        public async Task Local_NullItems_Throws()
        {
            var (_, service) = Create(false);
            service.Items = type => null;

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.FetchAsync<ClientLookup, Client>(typeof(EditInvoice)));
        }

        [Fact]
        public async Task Local_NotAuthorized_Throws()
        {
            var (context, service) = Create(false);
            context.Authorization.Deny = true;

            await Assert.ThrowsAsync<NotAuthorizedException>(() => service.FetchAsync<ClientLookup, Client>(typeof(EditInvoice)));
            Assert.Equal(0, service.Fetches);
        }

        [Fact]
        public async Task NullRequester_Throws()
        {
            var (_, service) = Create(false);

            await Assert.ThrowsAsync<ArgumentNullException>(() => service.FetchAsync<ClientLookup, Client>(null));
        }

        [Theory]
        [InlineData(false, typeof(NotAUseCase))]
        [InlineData(false, typeof(UnmarkedRequester))]
        [InlineData(false, typeof(ListContacts))]
        [InlineData(true, typeof(NotAUseCase))]
        [InlineData(true, typeof(UnmarkedRequester))]
        [InlineData(true, typeof(ListContacts))]
        public async Task RequesterNotDeclaringTheLookup_Throws(bool remote, Type requester)
        {
            var (context, service) = Create(remote);

            await Assert.ThrowsAsync<ArgumentException>(() => service.FetchAsync<ClientLookup, Client>(requester));
            Assert.Empty(context.Portal.Calls);
        }

        [Fact]
        public async Task Remote_ColdCache_FetchedAndKept()
        {
            var (context, service) = Create(true);

            var result = await service.FetchAsync<ClientLookup, Client>(typeof(EditInvoice));

            var call = Assert.Single(context.Portal.Calls);
            Assert.Equal(typeof(TestLookupService), call.UseCaseType);
            Assert.Equal(typeof(EditInvoice), call.Args[0]);
            Assert.Equal(new[] { typeof(ClientLookup), typeof(Client) }, call.GenericArgs);
            Assert.True(context.Cache.TryGet(typeof(ClientLookup), out LookupCache<Client, ClientLookup> kept));
            Assert.Same(result, kept);
            Assert.Equal(0, service.Fetches);

            context.Cache.InvalidateEntity(typeof(Client));
            Assert.False(context.Cache.TryGet(typeof(ClientLookup), out kept)); // kept with its entity type
        }

        [Fact]
        public async Task Remote_WarmCache_NoPortalCall_SameInstance()
        {
            var (context, service) = Create(true);

            var first = await service.FetchAsync<ClientLookup, Client>(typeof(EditInvoice));
            var second = await service.FetchAsync<ClientLookup, Client>(typeof(EditInvoice));

            Assert.Single(context.Portal.Calls);
            Assert.Same(first, second);
        }

        [Fact]
        public async Task Remote_WarmCache_RequesterNotDeclaring_StillRefused()
        {
            var (_, service) = Create(true);
            await service.FetchAsync<ClientLookup, Client>(typeof(EditInvoice));

            await Assert.ThrowsAsync<ArgumentException>(() => service.FetchAsync<ClientLookup, Client>(typeof(ListContacts)));
        }

        [Fact]
        public async Task Remote_LifetimeZero_NeverKept()
        {
            var (context, service) = Create(true);
            context.Portal.Respond = call => new LookupCache<Client, UncachedClientLookup>(
                new UncachedClientLookup[] { new UncachedClientLookupMap("c1") });

            await service.FetchAsync<UncachedClientLookup, Client>(typeof(EditInvoice));
            await service.FetchAsync<UncachedClientLookup, Client>(typeof(EditInvoice));

            Assert.Equal(2, context.Portal.Calls.Count);
        }

        [Fact]
        public async Task Remote_DroppedWhileFetching_ReturnedButNotKept()
        {
            var (context, service) = Create(true);
            context.Portal.HoldNext = true;

            var fetch = service.FetchAsync<ClientLookup, Client>(typeof(EditInvoice));
            context.Cache.InvalidateEntity(typeof(Client));
            var stale = new LookupCache<Client, ClientLookup>(new ClientLookup[] { new ClientLookupMap("old") });
            context.Portal.Held.SetResult(stale);

            Assert.Same(stale, await fetch);
            Assert.False(context.Cache.TryGet(typeof(ClientLookup), out LookupCache<Client, ClientLookup> _));

            await service.FetchAsync<ClientLookup, Client>(typeof(EditInvoice));
            Assert.Equal(2, context.Portal.Calls.Count);
        }

        [Fact]
        public async Task Remote_IdentityChangedWhileFetching_ReturnedButNotKept()
        {
            var (context, service) = Create(true);
            context.Portal.HoldNext = true;

            var fetch = service.FetchAsync<ClientLookup, Client>(typeof(EditInvoice));
            await context.Auth.RaiseIdentityChangedAsync();
            context.Portal.Held.SetResult(new LookupCache<Client, ClientLookup>(new ClientLookup[] { new ClientLookupMap("a") }));

            Assert.NotNull(await fetch);
            Assert.False(context.Cache.TryGet(typeof(ClientLookup), out LookupCache<Client, ClientLookup> _));
        }
    }
}
