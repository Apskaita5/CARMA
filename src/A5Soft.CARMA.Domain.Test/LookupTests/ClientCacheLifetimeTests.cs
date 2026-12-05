using System;
using A5Soft.CARMA.Domain.Tests.Fixtures.Lookups;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.LookupTests
{
    public class ClientCacheLifetimeTests
    {
        [Fact]
        public void Minutes_GiveTheLifetime()
        {
            Assert.Equal(TimeSpan.FromMinutes(5), new ClientCacheLifetimeAttribute(5).Lifetime);
            Assert.Equal(TimeSpan.FromMinutes(5), ClientCacheLifetimeAttribute.GetLifetime(typeof(CachedLookup)));
        }

        [Fact]
        public void Zero_CachingOff()
        {
            Assert.Equal(TimeSpan.Zero, ClientCacheLifetimeAttribute.GetLifetime(typeof(UncachedLookup)));
        }

        [Fact]
        public void Negative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClientCacheLifetimeAttribute(-1));
        }

        [Fact]
        public void NoAttributeOrNullType_Null()
        {
            Assert.Null(ClientCacheLifetimeAttribute.GetLifetime(typeof(ClientLookup)));
            Assert.Null(ClientCacheLifetimeAttribute.GetLifetime(null));
        }

        [Fact]
        public void RepositoryClass_InheritsTheBasesLifetime()
        {
            Assert.Equal(TimeSpan.FromMinutes(5), ClientCacheLifetimeAttribute.GetLifetime(typeof(CachedLookupMap)));
        }
    }
}
