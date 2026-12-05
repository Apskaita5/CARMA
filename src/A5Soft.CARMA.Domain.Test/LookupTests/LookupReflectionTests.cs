using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Tests.Fixtures.Lookups;
using System;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.LookupTests
{
    public class LookupReflectionTests
    {
        [Fact]
        public void IsLookup_AndEntityType()
        {
            Assert.True(typeof(ClientLookup).IsLookup());
            Assert.True(typeof(ClientLookupMap).IsLookup());
            Assert.Equal(typeof(Client), typeof(ClientLookupMap).GetLookupEntityType());
            Assert.False(typeof(InvoiceRow).IsLookup());
            Assert.Null(typeof(string).GetLookupEntityType());
        }

        [Fact]
        public void IsQueryResult()
        {
            Assert.True(typeof(InvoiceRow).IsQueryResult());
            Assert.True(typeof(TaxSettingsView).IsQueryResult());
            Assert.False(typeof(ClientLookup).IsQueryResult());
        }

        [Fact]
        public void SingletonLookup_AndItsSingleton()
        {
            Assert.True(typeof(TaxSettingsView).IsSingletonLookup());
            Assert.Equal(typeof(TaxSettings), typeof(TaxSettingsView).GetSingletonLookupSingletonType());
            Assert.False(typeof(InvoiceRow).IsSingletonLookup());
            Assert.Null(((Type)null).GetSingletonLookupSingletonType());
            Assert.False(((Type)null).IsSingletonLookup());
        }

        [Fact]
        public void ChildEntityTypes_OfTheSingleton_AtAnyDepth_ThroughNonEntities_EachOnce()
        {
            var children = typeof(TaxSettings).GetChildEntityTypes();

            Assert.Equal(3, children.Count);
            Assert.Contains(typeof(TaxRate), children);
            Assert.Contains(typeof(TaxBracket), children);
            Assert.Contains(typeof(TaxNote), children);
            Assert.DoesNotContain(typeof(TaxExtras), children);
        }

        [Fact]
        public void ChildEntityTypes_OfAnEntity()
        {
            Assert.Equal(new[] { typeof(ContactPerson) }, typeof(Client).GetChildEntityTypes());
        }

        [Fact]
        public void ChildEntityTypes_NoneForNoChildrenOrNonDomainTypes()
        {
            Assert.Empty(typeof(Invoice).GetChildEntityTypes());
            Assert.Empty(typeof(string).GetChildEntityTypes());
            Assert.Throws<ArgumentNullException>(() => ((Type)null).GetChildEntityTypes());
        }

        [Fact]
        public void ChildEntityTypes_SelfReferencingChild_NoEndlessLoop()
        {
            Assert.Empty(typeof(Category).GetChildEntityTypes());
        }

        [Fact]
        public void ChildEntityTypes_Cached()
        {
            Assert.Same(typeof(TaxSettings).GetChildEntityTypes(), typeof(TaxSettings).GetChildEntityTypes());
        }
    }
}
