using System;
using System.Linq;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Metadata
{
    [Collection("Culture")]
    public class EnumMetadataTests
    {
        private static IEnumMetadata Of<TEnum>() => new DefaultMetadataProvider().GetEnumMetadata(typeof(TEnum));

        [Fact]
        public void Values_LocalizedNames_InDisplayOrderThenValue()
        {
            var metadata = Of<MdColor>();

            using (new CultureScope("en-US"))
            {
                Assert.Equal(new[] { "Green", "Red", "Blue" }, metadata.Values.Select(v => v.Name));
                Assert.Equal(new[] { "Green colour", "Red colour", "Blue" },
                    metadata.Values.Select(v => v.GetDisplayName()));
                Assert.Equal("R", metadata.GetValueMetadata(MdColor.Red).GetDisplayShortName());
                Assert.Equal("The colour red", metadata.GetDisplayDescription(MdColor.Red));
            }
            Assert.Equal(typeof(int), metadata.UnderlyingType);
            Assert.False(metadata.IsFlags);
        }

        [Fact]
        public void GetDisplayName_DefinedValue_ItsName()
        {
            using (new CultureScope("en-US"))
            {
                Assert.Equal("Red colour", Of<MdColor>().GetDisplayName(MdColor.Red));
                Assert.Equal("Red colour", MdColor.Red.GetEnumDisplayName());
                Assert.Equal("Red colour", Of<MdColor>().GetDisplayName(1));
                Assert.Equal(string.Empty, Of<MdColor>().GetDisplayName(null));
            }
        }

        [Fact]
        public void GetDisplayName_FlagsOfTwoBits_NamesJoinedInDisplayOrder()
        {
            var metadata = Of<MdRights>();

            Assert.Equal("Read, Write", metadata.GetDisplayName(MdRights.Read | MdRights.Write));
            Assert.Equal("Read, Admin", metadata.GetDisplayName(MdRights.Admin | MdRights.Read));
            Assert.Equal(new[] { "Read", "Admin" },
                metadata.GetSetFlags(MdRights.Admin | MdRights.Read).Select(v => v.Name));
        }

        [Fact]
        public void GetDisplayName_FlagsZero_NoneMemberOrRawString()
        {
            Assert.Equal("None", Of<MdRights>().GetDisplayName(MdRights.None));
            Assert.Equal("0", Of<MdBits>().GetDisplayName((MdBits)0));
            Assert.Empty(Of<MdBits>().GetSetFlags((MdBits)0));
        }

        [Fact]
        public void GetDisplayName_UndefinedValues_TheEnumString()
        {
            Assert.Equal("99", Of<MdColor>().GetDisplayName((MdColor)99));
            Assert.Equal("9", Of<MdBits>().GetDisplayName((MdBits)9));
            Assert.Equal(8L, Of<MdBits>().GetUndefinedBits((MdBits)9));
            Assert.Empty(Of<MdColor>().GetSetFlags((MdColor)99));
        }

        [Fact]
        public void ToggleFlag_AddsAndRemovesABit_OtherEnumThrows()
        {
            var metadata = Of<MdRights>();
            var write = metadata.GetValueMetadata(nameof(MdRights.Write));

            Assert.Equal(MdRights.Read | MdRights.Write, metadata.ToggleFlag(MdRights.Read, write));
            Assert.Equal(MdRights.Read, metadata.ToggleFlag(MdRights.Read | MdRights.Write, write));
            Assert.Equal(MdRights.Write, metadata.ToggleFlag(null, write));
            Assert.Throws<ArgumentException>(() => metadata.ToggleFlag(MdRights.Read,
                Of<MdOtherBits>().GetValueMetadata(nameof(MdOtherBits.X))));
            Assert.Throws<ArgumentException>(() => metadata.ToggleFlag(MdRights.Read,
                metadata.GetValueMetadata(nameof(MdRights.None))));
            Assert.Throws<InvalidOperationException>(() => Of<MdColor>().ToggleFlag(MdColor.Red,
                Of<MdColor>().GetValueMetadata(nameof(MdColor.Red))));
        }

        [Fact]
        public void UlongEnum_TopBitSet_FormatsAndToggles()
        {
            var big = Of<MdBig>();
            var flags = Of<MdBigFlags>();
            var top = flags.GetValueMetadata(nameof(MdBigFlags.Top));

            Assert.Equal("Top", big.GetDisplayName(MdBig.Top));
            Assert.Equal(typeof(ulong), big.UnderlyingType);
            Assert.True(top.IsSingleBit);
            Assert.Equal(MdBigFlags.Low | MdBigFlags.Top, flags.ToggleFlag(MdBigFlags.Low, top));
            Assert.Equal(MdBigFlags.Low, flags.ToggleFlag(MdBigFlags.Low | MdBigFlags.Top, top));
            Assert.Contains("Top", flags.GetDisplayName(MdBigFlags.Low | MdBigFlags.Top));
            Assert.Equal(0L, flags.GetUndefinedBits(MdBigFlags.Low | MdBigFlags.Top));
        }

        [Fact]
        public void UlongEnum_TopBitSet_ValuesInValueOrder()
        {
            var flags = Of<MdBigFlags>();

            Assert.Equal(new[] { "Low", "Top" }, flags.Values.Select(v => v.Name));
            Assert.Equal("Low, Top", flags.GetDisplayName(MdBigFlags.Low | MdBigFlags.Top));
        }

        [Fact]
        public void GetValueMetadata_ByName_ExactCaseOnly()
        {
            var metadata = Of<MdColor>();

            Assert.Equal(MdColor.Red, metadata.GetValueMetadata("Red").Value);
            Assert.Null(metadata.GetValueMetadata("red"));
            Assert.Null(metadata.GetValueMetadata("Purple"));
            Assert.Null(metadata.GetValueMetadata((string)null));
        }

        [Fact]
        public void KeyWithoutText_ValueName_FlagsWithUndeclaredBits_Throws()
        {
            Assert.Equal("Blue", Of<MdColor>().GetDisplayName(MdColor.Blue));

            var ex = Assert.Throws<InvalidOperationException>(() => Of<MdBadFlags>());
            Assert.Contains("is [Flags], but bits 0x2 are only in combined values: declare each bit as a value of its own",
                ex.Message);
        }

        [Fact]
        public void CultureSwitchBetweenCalls_EachCallInItsCulture()
        {
            var metadata = Of<MdColor>();

            using (new CultureScope("lt-LT")) Assert.Equal("Raudona", metadata.GetDisplayName(MdColor.Red));
            using (new CultureScope("en-US")) Assert.Equal("Red colour", metadata.GetDisplayName(MdColor.Red));
            using (new CultureScope("lt-LT")) Assert.Equal("Raudona", MdColor.Red.GetEnumDisplayName());
        }
    }
}
