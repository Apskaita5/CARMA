using A5Soft.CARMA.Domain.Tests.Fixtures.Lookups;
using System.Collections.Generic;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.LookupTests
{
    public class LookupBaseTests
    {
        [Fact]
        public void RepositoryClass_SetsNormalizedId()
        {
            var lookup = new ClientLookupMap("  C-1 ");

            Assert.Equal("c-1", lookup.Id.Key);
        }

        [Fact]
        public void SameTypeSameId_Equal()
        {
            ClientLookup first = new ClientLookupMap("c1", "First");
            ClientLookup second = new ClientLookupMap("c1", "Second");

            Assert.True(first.Equals(second));
            Assert.True(first == second);
            Assert.False(first != second);
            Assert.Equal(first.GetHashCode(), second.GetHashCode());
        }

        [Fact]
        public void KeysDifferingInCaseAndSpaces_Equal()
        {
            Assert.True(new ClientLookupMap("ABC") == new ClientLookupMap(" abc "));
        }

        [Fact]
        public void DifferentIds_NotEqual()
        {
            ClientLookup first = new ClientLookupMap("c1");
            ClientLookup second = new ClientLookupMap("c2");

            Assert.False(first.Equals(second));
            Assert.True(first != second);
        }

        [Fact]
        public void TwoLookupTypesOfOneEntity_SameId_Equal()
        {
            LookupBase<Client> byName = new ClientLookupMap("c1");
            LookupBase<Client> byCode = new ClientCodeLookupMap("c1");

            Assert.True(byName.Equals(byCode));
            Assert.True(byName == byCode);
        }

        [Fact]
        public void ComparedWithNull()
        {
            ClientLookup lookup = new ClientLookupMap("c1");
            ClientLookup none = null;

            Assert.False(lookup == none);
            Assert.False(none == lookup);
            Assert.True(none == null);
            Assert.False(lookup.Equals(null));
            Assert.False(lookup.Equals((object)null));
            Assert.False(lookup.Equals("c1"));
        }

        [Fact]
        public void BothIdsNull_Equal_HashZero()
        {
            var first = new NullIdLookup();
            var second = new NullIdLookup();

            Assert.True(first.Equals(second));
            Assert.Equal(0, first.GetHashCode());
        }

        [Fact]
        public void ImplicitConversion_GivesId()
        {
            var lookup = new ClientLookupMap("c1");
            DomainEntityIdentity<Client> id = lookup;
            ClientLookup none = null;
            DomainEntityIdentity<Client> noId = none;

            Assert.Same(lookup.Id, id);
            Assert.Null(noId);
        }

        [Fact]
        public void EntityReference_TypeAndKey()
        {
            IDomainEntityReference lookup = new ClientLookupMap("C1");
            IDomainEntityReference empty = new NullIdLookup();

            Assert.Equal(typeof(Client), lookup.DomainEntityType);
            Assert.Equal("c1", lookup.DomainEntityKey);
            Assert.Equal(string.Empty, empty.DomainEntityKey);
        }

        [Fact]
        public void HashSetAndDictionary_FindByEqualLookup()
        {
            var set = new HashSet<ClientLookup> { new ClientLookupMap("c1"), new ClientLookupMap("C1"), new ClientLookupMap("c2") };
            var dictionary = new Dictionary<ClientLookup, int> { [new ClientLookupMap("c1")] = 1 };

            Assert.Equal(2, set.Count);
            Assert.Contains(new ClientLookupMap("c2"), set);
            Assert.Equal(1, dictionary[new ClientLookupMap(" c1")]);
        }

        [Theory]
        [InlineData("acm", true)]
        [InlineData("A1", true)]
        [InlineData("zzz", false)]
        public void Match_ThroughSearchable_UsesOverride(string search, bool expected)
        {
            ISearchable lookup = new ClientLookupMap("c1", "Acme", "A1");

            Assert.Equal(expected, lookup.Match(search));
        }

        [Fact]
        public void Match_EmptySearch_MatchesWithoutThrowing()
        {
            Assert.True(new ClientLookupMap("c1", null, null).Match(null));
            Assert.True(new ClientLookupMap("c1").Match("   "));
        }

        private sealed class NullIdLookup : LookupBase<Client>
        {
            public override bool Match(string searchString) => true;
        }
    }
}
