using System;
using System.Collections.Generic;
using System.Text.Json;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class DomainEntityIdentityTests
    {
        [Fact]
        public void Constructor_TrimsAndLowercases()
        {
            var identity = new DomainEntityIdentity<Product>("  AbC ");

            Assert.Equal("abc", identity.Key);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_NullOrWhitespace_Throws(string key)
        {
            Assert.Throws<ArgumentNullException>(() => new DomainEntityIdentity<Product>(key));
        }

        [Fact]
        public void Equality_CaseInsensitive()
        {
            var lower = new DomainEntityIdentity<Product>("abc");
            var upper = new DomainEntityIdentity<Product>("ABC");

            Assert.True(lower.Equals(upper));
            Assert.True(lower.Equals((object)upper));
            Assert.True(lower == upper);
            Assert.False(lower != upper);
        }

        [Fact]
        public void Operators_NullHandling()
        {
            var identity = new DomainEntityIdentity<Product>("a");
            DomainEntityIdentity<Product> none = null;

            Assert.True(none == null);
            Assert.False(identity == null);
            Assert.True(null != identity);
            Assert.False(identity.Equals(null));
        }

        [Fact]
        public void Implicit_FromWhitespace_IsNull()
        {
            DomainEntityIdentity<Product> blank = "   ";
            DomainEntityIdentity<Product> value = " X ";

            Assert.Null(blank);
            Assert.Equal("x", value.Key);
        }

        [Fact]
        public void Explicit_ToString_NullSafe()
        {
            DomainEntityIdentity<Product> none = null;

            Assert.Null((string)none);
            Assert.Equal("abc", (string)new DomainEntityIdentity<Product>("ABC"));
        }

        [Fact]
        public void GetHashCode_EqualForEqualIdentities()
        {
            Assert.Equal(new DomainEntityIdentity<Product>("abc").GetHashCode(),
                new DomainEntityIdentity<Product>("ABC").GetHashCode());
        }

        [Fact]
        public void DictionaryKey_FindsAcrossCase()
        {
            var map = new Dictionary<DomainEntityIdentity<Product>, string>
            {
                [new DomainEntityIdentity<Product>("abc")] = "found"
            };

            Assert.Equal("found", map[new DomainEntityIdentity<Product>("ABC")]);
        }

        [Fact]
        public void DomainEntityReference_TypeAndKey()
        {
            IDomainEntityReference reference = new DomainEntityIdentity<Product>("ABC");

            Assert.Equal(typeof(Product), reference.DomainEntityType);
            Assert.Equal("abc", reference.DomainEntityKey);
        }

        [Fact]
        public void Json_RoundTrip_EqualAndSameHash()
        {
            var identity = new DomainEntityIdentity<Product>("ABC");

            var json = JsonSerializer.Serialize(identity);
            var back = JsonSerializer.Deserialize<DomainEntityIdentity<Product>>(json);

            Assert.Equal(identity, back);
            Assert.Equal(identity.GetHashCode(), back.GetHashCode());
        }

        [Fact]
        public void DifferentTypeArgument_NotEqual()
        {
            object product = new DomainEntityIdentity<Product>("a");
            object order = new DomainEntityIdentity<Order>("a");

            Assert.False(product.Equals(order));
        }

        [Fact]
        public void ToString_IsKey()
        {
            Assert.Equal("abc", new DomainEntityIdentity<Product>("ABC").ToString());
        }
    }
}
