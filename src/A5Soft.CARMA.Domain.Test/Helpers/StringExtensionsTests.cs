using System;
using System.Collections.Generic;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Helpers
{
    public class StringExtensionsTests
    {
        [Theory]
        [InlineData(null, true)]
        [InlineData("", true)]
        [InlineData("\t\r\n ", true)]
        [InlineData(" ", true)]
        [InlineData(" a ", false)]
        public void IsNullOrWhiteSpace_AsStringIsNullOrWhiteSpace(string value, bool expected)
        {
            Assert.Equal(expected, value.IsNullOrWhiteSpace());
        }

        [Fact]
        public void ToBusinessException_UnwrapsAggregateAndInner()
        {
            var business = new BusinessException("rule");
            var wrapped = new AggregateException(new InvalidOperationException("other"),
                new InvalidOperationException("outer", business));

            Assert.Same(business, wrapped.ToBusinessException());
            Assert.Same(business, business.ToBusinessException());
            Assert.Null(new InvalidOperationException("plain").ToBusinessException());
            Assert.Null(((Exception)null).ToBusinessException());
        }

        [Fact]
        public void IsFoundInAny_BlankSearchMatches_CaseIgnored()
        {
            Assert.True(" ".IsFoundInAny());
            Assert.True("acme".IsFoundInAny(null, "The ACME Ltd"));
            Assert.False("acme".IsFoundInAny());
            Assert.False("acme".IsFoundInAny("other", null));
        }

        [Fact]
        public void ValueOrDefaultAndEnsureValidIdentity()
        {
            var dictionary = new Dictionary<string, int> { ["a"] = 1 };

            Assert.Equal(1, dictionary.ValueOrDefault("a"));
            Assert.Equal(0, dictionary.ValueOrDefault("b"));
            Assert.Throws<ArgumentException>(() => ((DomainEntityIdentity<Customer>)null).EnsureValidIdentityFor());
            new DomainEntityIdentity<Customer>("1").EnsureValidIdentityFor();
        }
    }
}
