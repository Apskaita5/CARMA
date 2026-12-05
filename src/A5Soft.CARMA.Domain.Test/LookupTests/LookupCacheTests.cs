using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Domain.Tests.Fixtures.Lookups;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.LookupTests
{
    public class LookupCacheTests
    {
        private static LookupCache<Client, ClientLookup> Cache(params string[] ids)
            => new LookupCache<Client, ClientLookup>(ids.Select(id => (ClientLookup)new ClientLookupMap(id)));

        [Fact]
        public void Built_CountAndOrderKept()
        {
            var cache = Cache("c3", "c1", "c2");

            Assert.Equal(3, cache.Count);
            Assert.Equal(new[] { "c3", "c1", "c2" }, cache.GetAll().Select(l => l.Id.Key));
            Assert.Equal(new[] { "c3", "c1", "c2" }, cache.Select(l => l.Id.Key));
        }

        [Fact]
        public void GetAll_IsReadOnly()
        {
            var all = Cache("c1").GetAll();

            var list = Assert.IsAssignableFrom<IList<ClientLookup>>(all);
            Assert.Throws<NotSupportedException>(() => list.Add(new ClientLookupMap("c2")));
        }

        [Fact]
        public void FindById_ExistingMissingNull()
        {
            var cache = Cache("c1", "c2");

            Assert.Equal("c2", cache.FindById(new DomainEntityIdentity<Client>("c2")).Id.Key);
            Assert.Null(cache.FindById(new DomainEntityIdentity<Client>("c9")));
            Assert.Null(cache.FindById(null));
        }

        [Fact]
        public void FindByKey_Normalized()
        {
            Assert.NotNull(Cache("c1").FindByKey("  C1 "));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void FindByKey_Blank_Null(string key)
        {
            Assert.Null(Cache("c1").FindByKey(key));
        }

        [Fact]
        public void ContainsAndTryGetById()
        {
            var cache = Cache("c1");

            Assert.True(cache.Contains(new DomainEntityIdentity<Client>("c1")));
            Assert.True(cache.TryGetById(new DomainEntityIdentity<Client>("c1"), out var found));
            Assert.NotNull(found);
            Assert.False(cache.Contains(new DomainEntityIdentity<Client>("c2")));
            Assert.False(cache.Contains(null));
            Assert.False(cache.TryGetById(null, out var none));
            Assert.Null(none);
            Assert.False(cache.TryGetById(new DomainEntityIdentity<Client>("c2"), out none));
            Assert.Null(none);
        }

        [Fact]
        public void NullSequence_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new LookupCache<Client, ClientLookup>(null));
        }

        [Fact]
        public void NullItem_Throws()
        {
            Assert.Throws<InvalidOperationException>(() =>
                new LookupCache<Client, ClientLookup>(new ClientLookup[] { new ClientLookupMap("c1"), null }));
        }

        [Fact]
        public void ItemWithoutId_Throws()
        {
            Assert.Throws<InvalidOperationException>(() =>
                new LookupCache<Client, ClientLookup>(new ClientLookup[] { new ClientLookupMap(null) }));
        }

        [Fact]
        public void DuplicateId_Throws_NamingIdAndType()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => Cache("c1", "c2", "c1"));

            Assert.Contains("c1", ex.Message);
            Assert.Contains(nameof(ClientLookup), ex.Message);
        }

        [Fact]
        public void DuplicateIdDifferingInCase_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => Cache("c1", "C1"));
        }

        [Fact]
        public void SourceChangedAfterBuilding_CacheUnchanged()
        {
            var source = new List<ClientLookup> { new ClientLookupMap("c1") };
            var cache = new LookupCache<Client, ClientLookup>(source);

            source.Add(new ClientLookupMap("c2"));

            Assert.Equal(1, cache.Count);
        }

        [Fact]
        public void Empty()
        {
            var cache = Cache();

            Assert.Equal(0, cache.Count);
            Assert.Empty(cache.GetAll());
        }
    }
}
