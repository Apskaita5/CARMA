using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Fixtures.Helpers;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Helpers
{
    public class TypeExtensionsTests
    {
        [Theory]
        [InlineData(typeof(string), true)]
        [InlineData(typeof(int), true)]
        [InlineData(typeof(MdColor), true)]
        [InlineData(typeof(DateTimeOffset), true)]
        [InlineData(typeof(int?), true)]
        [InlineData(typeof(DomainEntityIdentity<Customer>), true)]
        [InlineData(typeof(Action), true)]
        [InlineData(typeof(IReadOnlyList<string>), true)]
        [InlineData(typeof(ImmutableList<int>), true)]
        [InlineData(typeof(List<int>), false)]
        [InlineData(typeof(IReadOnlyList<List<int>>), false)]
        [InlineData(typeof(RfBase), false)]
        public void IsImmutable_AsDocumented(Type type, bool expected)
        {
            Assert.Equal(expected, type.IsImmutable());
        }

        [Fact]
        public void FindProperty_HiddenBase_TheDerivedOne_InterfaceInherited()
        {
            Assert.Equal(typeof(int), typeof(RfDerived).FindProperty(nameof(RfDerived.Hidden)).PropertyType);
            Assert.Equal(typeof(IRfFirst), typeof(IRfSecond).FindProperty(nameof(IRfFirst.First)).DeclaringType);
            Assert.Null(typeof(RfDerived).FindProperty("Unknown"));
            Assert.Null(typeof(RfDerived).FindProperty(null));
        }

        [Fact]
        public void GetTypeHierarchy_UntilAndWithoutObject()
        {
            Assert.Equal(new[] { typeof(RfDerived), typeof(RfBase) }, typeof(RfDerived).GetTypeHierarchy());
            Assert.Equal(new[] { typeof(RfDerived) }, typeof(RfDerived).GetTypeHierarchy(t => t == typeof(RfBase)));
            Assert.Equal(new[] { typeof(Product) }, typeof(Product).GetTypeHierarchy(DomainTypes.IsFrameworkType));
        }

        [Fact]
        public void GenericHelpers_BaseInterfaceAndTask()
        {
            Assert.True(typeof(List<int>).IsGenericTypeOf(typeof(List<>)));
            Assert.Equal(typeof(DomainEntity<Product>), typeof(Product).FindGenericBase(typeof(DomainEntity<>)));
            Assert.True(typeof(Product).DerivesFromGeneric(typeof(DomainObject<>)));
            Assert.Equal(typeof(IEnumerable<int>), typeof(List<int>).FindGenericInterface(typeof(IEnumerable<>)));
            Assert.True(typeof(Task<int>).IsTask());
            Assert.Equal(typeof(int), typeof(Task<int>).GetTaskResultType());
            Assert.Null(typeof(Task).GetTaskResultType());
        }

        [Fact]
        public void CollectionElementTypeAndUnwrapNullable()
        {
            Assert.Equal(typeof(int), typeof(int[]).GetCollectionElementType());
            Assert.Equal(typeof(string), typeof(List<string>).GetCollectionElementType());
            Assert.Null(typeof(string).GetCollectionElementType());
            Assert.Equal(typeof(int), typeof(int?).UnwrapNullable());
            Assert.Equal(typeof(int), typeof(int).UnwrapNullable());
            Assert.Null(((Type)null).UnwrapNullable());
        }

        [Fact]
        public void DomainTypes_Classification()
        {
            Assert.True(typeof(Product).IsDomainObject());
            Assert.Equal(typeof(Product), typeof(Product).GetDomainEntityArgument());
            Assert.True(typeof(DomainBindingList<OrderLine>).IsChildList());
            Assert.Equal(typeof(OrderLine), typeof(DomainBindingList<OrderLine>).GetChildListItemType());
            Assert.True(typeof(CustomerLookup).IsLookup());
            Assert.Equal(typeof(Customer), typeof(CustomerLookup).GetLookupEntityType());
            Assert.Equal(typeof(OrderLine.Dto), typeof(OrderLine).GetDtoType());
            Assert.True(typeof(DomainObject<>).IsFrameworkType());
            Assert.False(typeof(Product).IsFrameworkType());
        }
    }
}
