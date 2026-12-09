using System;
using System.Collections.Generic;
using A5Soft.CARMA.Domain.Orm;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Helpers
{
    // every key conversion of an identity, for the same cases: a valid key, no identity, an empty (zero) key and a key
    // of another format
    public class OrmConversionTests
    {
        private static readonly Guid Key = new Guid("6f9619ff-8b86-d011-b42d-00c04fc964ff");

        private static DomainEntityIdentity<Customer> Id(string key) => new DomainEntityIdentity<Customer>(key);

        // the conversion, a valid key and its value, the empty key
        public static IEnumerable<object[]> Strict() => new List<object[]>
        {
            new object[] { "AsInteger", (Func<DomainEntityIdentity<Customer>, object>)(i => i.AsInteger()), "42", 42, "0" },
            new object[] { "AsLong", (Func<DomainEntityIdentity<Customer>, object>)(i => i.AsLong()), "42", 42L, "0" },
            new object[] { "AsUInt", (Func<DomainEntityIdentity<Customer>, object>)(i => i.AsUInt()), "42", 42u, "0" },
            new object[] { "AsULong", (Func<DomainEntityIdentity<Customer>, object>)(i => i.AsULong()), "42", 42UL, "0" },
            new object[] { "AsGuid", (Func<DomainEntityIdentity<Customer>, object>)(i => i.AsGuid()), Key.ToString("N"),
                Key, Guid.Empty.ToString("N") }
        };

        public static IEnumerable<object[]> Nullable() => new List<object[]>
        {
            new object[] { "AsNullableInteger", (Func<DomainEntityIdentity<Customer>, object>)(i => i.AsNullableInteger()),
                "42", 42, "0" },
            new object[] { "AsNullableLong", (Func<DomainEntityIdentity<Customer>, object>)(i => i.AsNullableLong()),
                "42", 42L, "0" },
            new object[] { "AsNullableUInt", (Func<DomainEntityIdentity<Customer>, object>)(i => i.AsNullableUInt()),
                "42", 42u, "0" },
            new object[] { "AsNullableULong", (Func<DomainEntityIdentity<Customer>, object>)(i => i.AsNullableULong()),
                "42", 42UL, "0" },
            new object[] { "AsNullableGuid", (Func<DomainEntityIdentity<Customer>, object>)(i => i.AsNullableGuid()),
                Key.ToString("D"), Key, Guid.Empty.ToString("D") }
        };

        [Theory]
        [MemberData(nameof(Strict))]
        public void Strict_Valid_Read_NullThrows_EmptyOrOtherFormatThrows(string conversion,
            Func<DomainEntityIdentity<Customer>, object> convert, string valid, object expected, string empty)
        {
            Assert.Equal(expected, convert(Id(valid)));
            Assert.Throws<ArgumentNullException>(() => convert(null));
            Assert.Throws<ArgumentException>(() => convert(Id(empty)));
            Assert.Throws<ArgumentException>(() => convert(Id("x1")));
        }

        [Theory]
        [MemberData(nameof(Nullable))]
        public void Nullable_Valid_Read_NullOrEmptyIsNull_OtherFormatThrows(string conversion,
            Func<DomainEntityIdentity<Customer>, object> convert, string valid, object expected, string empty)
        {
            Assert.Equal(expected, convert(Id(valid)));
            Assert.Null(convert(null));
            Assert.Null(convert(Id(empty)));
            var thrown = Assert.Throws<ArgumentException>(() => convert(Id("x1")));
            Assert.Equal("identity", thrown.ParamName);
        }

        [Theory]
        [InlineData("4294967296")]
        [InlineData("-1")]
        public void UInt_OutOfRange_Throws(string key)
        {
            Assert.Throws<ArgumentException>(() => Id(key).AsUInt());
            Assert.Throws<ArgumentException>(() => Id(key).AsNullableUInt());
        }

        [Fact]
        public void Integer_BeyondInt_Throws()
        {
            Assert.Throws<ArgumentException>(() => Id("2147483648").AsInteger());
            Assert.Throws<ArgumentException>(() => Id("2147483648").AsNullableInteger());
            Assert.Equal(2147483648L, Id("2147483648").AsLong());
        }

        [Fact]
        public void ToIdentity_PlainULongAndGuid_StringTrimmedLowercased()
        {
            Assert.Equal("7", 7UL.ToIdentity<Customer>().Key);
            Assert.Null(0UL.ToIdentity<Customer>());
            Assert.Equal(Key.ToString("N"), ((Guid?)Key).ToIdentity<Customer>().Key);
            Assert.Null(((Guid?)Guid.Empty).ToIdentity<Customer>());
            Assert.Equal("ab-1", " AB-1 ".ToIdentity<Customer>().Key);
            Assert.Null(((string)null).ToIdentity<Customer>());
            Assert.Null(((uint?)null).ToIdentity<Customer>());
            Assert.Null(((int?)0).ToIdentity<Customer>());
        }

        [Fact]
        public void RoundTrip_EveryKeyType()
        {
            Assert.Equal(int.MaxValue, int.MaxValue.ToIdentity<Customer>().AsInteger());
            Assert.Equal(long.MaxValue, long.MaxValue.ToIdentity<Customer>().AsLong());
            Assert.Equal(uint.MaxValue, uint.MaxValue.ToIdentity<Customer>().AsUInt());
            Assert.Equal(ulong.MaxValue, ulong.MaxValue.ToIdentity<Customer>().AsULong());
            Assert.Equal(Key, Key.ToIdentity<Customer>().AsGuid());
        }
    }
}
