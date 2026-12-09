using System;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Fixtures.Helpers;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Helpers
{
    // the argument checks and the less common paths of the reflection helpers
    public class ReflectionEdgeTests
    {
        [Fact]
        public void NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => ((PropertyInfo)null).GetCustomAttributesWithInheritance<TagAttribute>());
            Assert.Throws<ArgumentNullException>(() => ((PropertyInfo)null).GetCustomAttributeWithInheritance<TagAttribute>());
            Assert.Throws<ArgumentNullException>(() => ((Type)null).GetPublicProperties());
            Assert.Throws<ArgumentNullException>(() => ((Type)null).GetPublicProperties(p => true));
            Assert.Throws<ArgumentNullException>(() => ((Type)null).IsConvertableTo(typeof(object)));
            Assert.Throws<ArgumentNullException>(() => typeof(object).IsConvertableTo(null));
        }

        [Fact]
        public void GetPublicProperties_Filter_NeitherClassNorInterface_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => typeof(int).GetPublicProperties(p => true));
            Assert.Throws<InvalidOperationException>(() => typeof(Status).GetPublicProperties(p => true));
        }

        [Fact]
        public void GetPublicProperties_Generic_AllOfTheClass()
        {
            var names = A5Soft.CARMA.Domain.Reflection.Extensions.GetPublicProperties<RfCodeDerived>()
                .Select(p => p.Name).ToList();

            Assert.Equal(new[] { "Code" }, names);
        }

        [Theory]
        [InlineData(typeof(int), typeof(int), true)]
        [InlineData(typeof(string), typeof(object), true)]
        [InlineData(typeof(RfDerived), typeof(IRfTagged), true)]
        [InlineData(typeof(RfDerived), typeof(RfBase), true)]
        [InlineData(typeof(RfBase), typeof(RfDerived), false)]
        [InlineData(typeof(object), typeof(string), false)]
        // an implicit conversion declared by the source type
        [InlineData(typeof(Convertible), typeof(string), true)]
        [InlineData(typeof(Convertible), typeof(int), false)]
        public void IsConvertableTo_AssignableOrImplicitBySource(Type type, Type destination, bool expected)
        {
            Assert.Equal(expected, type.IsConvertableTo(destination));
        }

        [Fact]
        public void PropertyAttributes_OfAnInterfaceProperty_OwnOnly()
        {
            var property = typeof(IRfTagged).GetProperty(nameof(IRfTagged.Name));

            Assert.Equal(new[] { "interface" },
                property.GetCustomAttributesWithInheritance<TagAttribute>().Select(t => t.Value));
            Assert.Equal("interface", property.GetCustomAttributeWithInheritance<TagAttribute>().Value);
        }

        [Fact]
        public void EnumDisplay_NullValue_Empty_ValueNamed()
        {
            Status? none = null;
            Status? posted = Status.Posted;

            Assert.Equal(string.Empty, none.GetEnumDisplayName());
            Assert.Equal(string.Empty, none.GetEnumDisplayShortName());
            Assert.Equal(string.Empty, none.GetEnumDisplayDescription());
            Assert.Equal("Posted", posted.GetEnumDisplayName());
            Assert.Equal("Posted", Status.Posted.GetEnumDisplayShortName());
            Assert.Equal(string.Empty, Status.Posted.GetEnumDisplayDescription());
        }

        public sealed class Convertible
        {
            public static implicit operator string(Convertible value) => "converted";
        }
    }
}
