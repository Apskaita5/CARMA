using System;
using System.Linq;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Tests.Fixtures.Helpers;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Helpers
{
    public class ReflectionTests
    {
        [Fact]
        public void GetCustomAttributesWithInheritance_Property_ClassBaseInterface_ClassFirst()
        {
            var tags = typeof(RfDerived).GetProperty(nameof(RfDerived.Name))
                .GetCustomAttributesWithInheritance<TagAttribute>();

            Assert.Equal(new[] { "class", "base", "interface" }, tags.Select(t => t.Value));
        }

        [Fact]
        public void GetCustomAttributeWithInheritance_Property_OwnFirst()
        {
            Assert.Equal("class", typeof(RfDerived).GetProperty(nameof(RfDerived.Name))
                .GetCustomAttributeWithInheritance<TagAttribute>().Value);
            Assert.Null(typeof(RfBase).GetProperty(nameof(RfBase.Hidden)).GetCustomAttributeWithInheritance<TagAttribute>());
        }

        [Fact]
        public void GetCustomAttributesWithInheritance_InterfaceImplementedOnlyByTheDerivedClass_Found()
        {
            var property = typeof(RfCodeDerived).GetProperty(nameof(RfCodeDerived.Code));

            Assert.Equal(typeof(RfCodeBase), property.DeclaringType);
            Assert.Equal(new[] { "coded" }, property.GetCustomAttributesWithInheritance<TagAttribute>().Select(t => t.Value));
            Assert.Equal("coded", property.GetCustomAttributeWithInheritance<TagAttribute>().Value);
        }

        [Fact]
        public void GetCustomAttributesWithInheritance_Type_ClassBasesAndInterfaces()
        {
            Assert.Equal(new[] { "class", "base", "interface" },
                typeof(RfDerived).GetCustomAttributesWithInheritance<TagAttribute>().Select(t => t.Value));
            Assert.Throws<ArgumentNullException>(() => ((Type)null).GetCustomAttributesWithInheritance<TagAttribute>());
        }

        [Fact]
        public void GetPublicProperties_Class_DerivedHidesByName()
        {
            var names = typeof(RfDerived).GetPublicProperties().Select(p => p.Name + ":" + p.PropertyType.Name).ToList();

            Assert.Contains("Name:String", names);
            Assert.Contains("Hidden:Int32", names);
        }

        [Fact]
        public void GetPublicProperties_InterfaceWithBaseInterfaces_OwnFirstNoDuplicates()
        {
            var properties = typeof(IRfSecond).GetPublicProperties();

            Assert.Equal(new[] { "Second", "Shared", "First" }, properties.Select(p => p.Name));
            Assert.Equal(typeof(IRfSecond), properties.Single(p => p.Name == "Shared").DeclaringType);
        }

        [Fact]
        public void GetPublicProperties_Filter_AndNonClassThrows()
        {
            Assert.Equal(new[] { "First" }, typeof(IRfSecond).GetPublicProperties(p => p.Name == "First").Select(p => p.Name));
            Assert.Equal(new[] { "Code" }, A5Soft.CARMA.Domain.Reflection.Extensions.GetPublicProperties<RfCodeDerived>(p => p.Name == "Code").Select(p => p.Name));
            Assert.Throws<InvalidOperationException>(() => typeof(int).GetPublicProperties());
            Assert.Throws<ArgumentNullException>(() => typeof(RfBase).GetPublicProperties(null));
        }

        [Fact]
        public void EnumInfo_DefinedAndUndeclaredBits()
        {
            var bits = typeof(MdBits).GetEnumInfo();
            var bad = typeof(MdBadFlags).GetEnumInfo();

            Assert.Equal(3L, bits.DefinedBits);
            Assert.Equal(0L, bits.UndeclaredBits);
            Assert.Equal(2L, bad.UndeclaredBits);
            Assert.True(bits.IsDefined(MdBits.A | MdBits.B));
            Assert.False(bits.IsDefined((MdBits)4));
            Assert.False(typeof(MdColor).GetEnumInfo().IsDefined((MdColor)99));
            Assert.Same(bits, EnumInfo.Get(typeof(MdBits)));
        }

        [Fact]
        public void EnumInfo_UlongTopBit_AndOtherEnumType()
        {
            var info = typeof(MdBig).GetEnumInfo();

            Assert.Equal(long.MinValue, info.ToRaw(MdBig.Top));
            Assert.True(EnumInfo.IsSingleBit(info.ToRaw(MdBig.Top)));
            Assert.False(EnumInfo.IsSingleBit(3));
            Assert.Throws<ArgumentException>(() => info.ToRaw(MdColor.Red));
            Assert.Throws<ArgumentException>(() => EnumInfo.Get(typeof(int)));
        }
    }
}
