using A5Soft.CARMA.Domain.Tests.Fixtures.Lookups;
using System;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.LookupTests
{
    public class LookupCacheFactoryTests
    {
        [Fact]
        public void GetCacheType_ClosesOverEntityAndLookup_Cached()
        {
            var first = LookupCacheFactory.GetCacheType<ClientLookup>();

            Assert.Equal(typeof(LookupCache<Client, ClientLookup>), first);
            Assert.Same(first, LookupCacheFactory.GetCacheType<ClientLookup>());
        }

        [Fact]
        public void Create_Works()
        {
            var cache = LookupCacheFactory.Create<ClientLookup>(new ClientLookup[] { new ClientLookupMap("c1") });

            Assert.Equal(1, cache.Count);
            Assert.NotNull(cache.FindByKey("c1"));
        }

        [Fact]
        public void Create_DuplicateIds_TheCachesOwnException()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => LookupCacheFactory.Create<ClientLookup>(
                new ClientLookup[] { new ClientLookupMap("c1"), new ClientLookupMap("c1") }));

            Assert.Contains("duplicate", ex.Message);
        }

        [Fact]
        public void Create_Null_Unwrapped()
        {
            Assert.Throws<ArgumentNullException>(() => LookupCacheFactory.Create<ClientLookup>(null));
        }

        [Fact]
        public void TypeWithoutLookupBase_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => LookupCacheFactory.GetCacheType<LooseLookup>());
        }
    }
}
