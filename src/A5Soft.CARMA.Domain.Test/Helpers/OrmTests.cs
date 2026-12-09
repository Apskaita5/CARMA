using System;
using A5Soft.CARMA.Domain.Orm;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Helpers
{
    public class OrmTests
    {
        [Fact]
        public void ToIdentity_IntAndLong_PlainAndNullable()
        {
            Assert.Equal("42", 42.ToIdentity<Customer>().Key);
            Assert.Equal("42", ((int?)42).ToIdentity<Customer>().Key);
            Assert.Equal("9223372036854775807", long.MaxValue.ToIdentity<Customer>().Key);
            Assert.Null(((long?)null).ToIdentity<Customer>());
        }

        [Fact]
        public void ToIdentity_UIntAndULong_PlainAndNullable()
        {
            Assert.Equal("4294967295", uint.MaxValue.ToIdentity<Customer>().Key);
            Assert.Equal("18446744073709551615", ((ulong?)ulong.MaxValue).ToIdentity<Customer>().Key);
            Assert.Null(0u.ToIdentity<Customer>());
            Assert.Null(((ulong?)null).ToIdentity<Customer>());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void ToIdentity_ZeroOrNegative_Null(int key)
        {
            Assert.Null(key.ToIdentity<Customer>());
            Assert.Null(((long)key).ToIdentity<Customer>());
        }

        [Fact]
        public void ToIdentity_Guid_FormatN()
        {
            var id = Guid.Parse("6f9619ff-8b86-d011-b42d-00c04fc964ff");

            Assert.Equal("6f9619ff8b86d011b42d00c04fc964ff", id.ToIdentity<Customer>().Key);
            Assert.Null(Guid.Empty.ToIdentity<Customer>());
            Assert.Null(((Guid?)null).ToIdentity<Customer>());
            Assert.Null(" ".ToIdentity<Customer>());
        }

        [Fact]
        public void AsGuid_ReadsFormatsNAndD()
        {
            var id = Guid.NewGuid();

            Assert.Equal(id, new DomainEntityIdentity<Customer>(id.ToString("N")).AsGuid());
            Assert.Equal(id, new DomainEntityIdentity<Customer>(id.ToString("D")).AsGuid());
            Assert.Throws<ArgumentException>(() => new DomainEntityIdentity<Customer>(Guid.Empty.ToString()).AsGuid());
            Assert.Null(new DomainEntityIdentity<Customer>(Guid.Empty.ToString()).AsNullableGuid());
            Assert.Null(((DomainEntityIdentity<Customer>)null).AsNullableGuid());
        }

        [Theory]
        [InlineData("1e3")]
        [InlineData("1,000")]
        [InlineData("+42")]
        [InlineData("-1")]
        [InlineData("0")]
        public void AsInteger_StrictDigitsOnly(string key)
        {
            var identity = new DomainEntityIdentity<Customer>(key);

            Assert.Throws<ArgumentException>(() => identity.AsInteger());
            Assert.Throws<ArgumentException>(() => identity.AsLong());
            Assert.Throws<ArgumentException>(() => identity.AsUInt());
            Assert.Throws<ArgumentException>(() => identity.AsULong());
        }

        [Fact]
        public void AsInteger_Digits_Read()
        {
            var identity = new DomainEntityIdentity<Customer>("42");

            Assert.Equal(42, identity.AsInteger());
            Assert.Equal(42L, identity.AsLong());
            Assert.Equal(42u, identity.AsUInt());
            Assert.Equal(42ul, identity.AsULong());
        }

        [Fact]
        public void NullableVariants_NullIdentityOrZero_Null()
        {
            DomainEntityIdentity<Customer> none = null;

            Assert.Null(none.AsNullableInteger());
            Assert.Null(none.AsNullableLong());
            Assert.Null(none.AsNullableUInt());
            Assert.Null(none.AsNullableULong());
            Assert.Null(new DomainEntityIdentity<Customer>("0").AsNullableInteger());
            Assert.Throws<ArgumentException>(() => new DomainEntityIdentity<Customer>("x").AsNullableLong());
            Assert.Throws<ArgumentNullException>(() => none.AsInteger());
        }

        [Fact]
        public void AsULong_BeyondLong_Read()
        {
            Assert.Equal(ulong.MaxValue, new DomainEntityIdentity<Customer>("18446744073709551615").AsULong());
            Assert.Throws<ArgumentException>(() => new DomainEntityIdentity<Customer>("18446744073709551615").AsLong());
        }

        [Fact]
        public void IsValidKey_PositiveOrNonEmptyOnly()
        {
            Assert.True(1.IsValidKey());
            Assert.False(0.IsValidKey());
            Assert.False(((int?)null).IsValidKey());
            Assert.True(((long?)5).IsValidKey());
            Assert.False((-5L).IsValidKey());
            Assert.True(1u.IsValidKey());
            Assert.False(((uint?)0).IsValidKey());
            Assert.True(ulong.MaxValue.IsValidKey());
            Assert.False(((ulong?)null).IsValidKey());
            Assert.False(Guid.Empty.IsValidKey());
            Assert.True(((Guid?)Guid.NewGuid()).IsValidKey());
            Assert.False(" ".IsValidKey());
            Assert.True("0".IsValidKey());
        }
    }
}
