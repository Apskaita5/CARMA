using System;
using System.Threading.Tasks;
using A5Soft.CARMA.Application.Caching;
using A5Soft.CARMA.Application.Tests.Fixtures;
using A5Soft.CARMA.Application.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Application.Tests
{
    public class ClientCacheTests
    {
        private readonly FakeAuthentication _auth = new FakeAuthentication();
        private readonly ClockedClientCache _cache;

        public ClientCacheTests()
        {
            _cache = new ClockedClientCache(_auth);
        }

        private bool Keep(Type key, Type entityType = null)
            => _cache.Set(key, "value", TimeSpan.FromMinutes(10), _cache.Version, entityType);

        [Fact]
        public void SetWithTheCurrentVersion_ThenTryGet()
        {
            Assert.True(Keep(typeof(ClientLookup)));

            Assert.True(_cache.TryGet(typeof(ClientLookup), out string value));
            Assert.Equal("value", value);
        }

        [Fact]
        public void NullValueOrNoLifetime_NothingKept()
        {
            Assert.False(_cache.Set<string>(typeof(ClientLookup), null, TimeSpan.FromMinutes(1), _cache.Version));
            Assert.False(_cache.Set(typeof(ClientLookup), "v", TimeSpan.Zero, _cache.Version));
            Assert.False(_cache.Set(typeof(ClientLookup), "v", TimeSpan.FromMinutes(-1), _cache.Version));
            Assert.False(_cache.TryGet(typeof(ClientLookup), out string _));
        }

        [Fact]
        public void TryGet_OfAnotherType_False()
        {
            Keep(typeof(ClientLookup));

            Assert.False(_cache.TryGet(typeof(ClientLookup), out int _));
        }

        [Fact]
        public void Expiry()
        {
            Keep(typeof(ClientLookup));

            _cache.Now = _cache.Now.AddMinutes(10).AddTicks(-1);
            Assert.True(_cache.TryGet(typeof(ClientLookup), out string _));

            _cache.Now = _cache.Now.AddTicks(1);
            Assert.False(_cache.TryGet(typeof(ClientLookup), out string _));

            _cache.Now = _cache.Now.AddMinutes(-5);
            Assert.False(_cache.TryGet(typeof(ClientLookup), out string _)); // removed when found expired
        }

        [Fact]
        public void EveryDrop_ChangesTheVersion()
        {
            var version = _cache.Version;
            _cache.Invalidate(typeof(ClientLookup));
            Assert.NotEqual(version, _cache.Version);

            version = _cache.Version;
            _cache.InvalidateEntity(typeof(Client));
            Assert.NotEqual(version, _cache.Version);

            version = _cache.Version;
            _cache.Clear();
            Assert.NotEqual(version, _cache.Version);
        }

        [Fact]
        public void SetWithAVersionReadBeforeADrop_Refused()
        {
            var version = _cache.Version;
            _cache.Invalidate(typeof(InvoiceSummary));

            Assert.False(_cache.Set(typeof(ClientLookup), "stale", TimeSpan.FromMinutes(10), version));
            Assert.False(_cache.TryGet(typeof(ClientLookup), out string _));
        }

        [Fact]
        public async Task SetWithAVersionReadBeforeAnIdentityChange_Refused()
        {
            Keep(typeof(ContactLookup));
            var version = _cache.Version;

            await _auth.RaiseIdentityChangedAsync();

            Assert.False(_cache.Set(typeof(ClientLookup), "another identity's", TimeSpan.FromMinutes(10), version));
            Assert.False(_cache.TryGet(typeof(ContactLookup), out string _));
        }

        [Fact]
        public void InvalidateEntity_DropsOnlyThatEntitysValues()
        {
            Keep(typeof(TaxRateLookup), typeof(TaxRate));
            Keep(typeof(ClientLookup), typeof(Client));
            Keep(typeof(InvoiceSummary));

            _cache.InvalidateEntity(typeof(TaxRate));

            Assert.False(_cache.TryGet(typeof(TaxRateLookup), out string _));
            Assert.True(_cache.TryGet(typeof(ClientLookup), out string _));
            Assert.True(_cache.TryGet(typeof(InvoiceSummary), out string _));
        }

        [Fact]
        public void InvalidateEntityWithChildren_DropsTheChildEntitiesValuesToo()
        {
            Keep(typeof(TaxSettingsView), typeof(TaxSettings));
            Keep(typeof(TaxRateLookup), typeof(TaxRate));
            Keep(typeof(string), typeof(TaxBracket));
            Keep(typeof(ClientLookup), typeof(Client));

            _cache.InvalidateEntityWithChildren(typeof(TaxSettings));

            Assert.False(_cache.TryGet(typeof(TaxSettingsView), out string _));
            Assert.False(_cache.TryGet(typeof(TaxRateLookup), out string _));
            Assert.False(_cache.TryGet(typeof(string), out string _));
            Assert.True(_cache.TryGet(typeof(ClientLookup), out string _));
        }

        [Fact]
        public void InvalidateEntityWithChildren_Nulls_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => ((IClientCache)null).InvalidateEntityWithChildren(typeof(Client)));
            Assert.Throws<ArgumentNullException>(() => _cache.InvalidateEntityWithChildren(null));
        }

        [Fact]
        public void NullKeys_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => _cache.TryGet(null, out string _));
            Assert.Throws<ArgumentNullException>(() => _cache.Set(null, "v", TimeSpan.FromMinutes(1), _cache.Version));
            Assert.Throws<ArgumentNullException>(() => _cache.Invalidate(null));
            Assert.Throws<ArgumentNullException>(() => _cache.InvalidateEntity(null));
        }

        [Fact]
        public async Task Dispose_Unsubscribes()
        {
            Assert.Equal(1, _auth.Subscribers);

            _cache.Dispose();
            Keep(typeof(ClientLookup));
            await _auth.RaiseIdentityChangedAsync();

            Assert.Equal(0, _auth.Subscribers);
            Assert.True(_cache.TryGet(typeof(ClientLookup), out string _));
        }
    }
}
