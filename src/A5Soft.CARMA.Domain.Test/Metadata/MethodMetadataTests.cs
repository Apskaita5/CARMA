using System;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Metadata
{
    [Collection("Culture")]
    public class MethodMetadataTests : IDisposable
    {
        // the texts asserted without a scope of their own are the English ones, whatever the machine's culture
        private readonly CultureScope _culture = new CultureScope("en-US");

        public void Dispose() => _culture.Dispose();

        private static IMethodMetadata Of<T>(string method)
            => new DefaultMetadataProvider().GetEntityMetadata(typeof(T)).Methods.TryGetValue(method, out var result)
                ? result : null;

        [Fact]
        public void OwnDescription_NameResolvedPerCulture()
        {
            var approve = Of<MdMethodBase>(nameof(MdMethodBase.Approve));

            Assert.Equal("Approve", approve.Name);
            using (new CultureScope("en-US")) Assert.Equal("Approve the invoice", approve.GetDisplayName());
            using (new CultureScope("lt-LT")) Assert.Equal("Patvirtinti sąskaitą", approve.GetDisplayName());
        }

        [Fact]
        public void OverrideWithItsOwnDescription_OwnTexts()
        {
            Assert.Equal("Reject the invoice", Of<MdMethodLeaf>(nameof(MdMethodLeaf.Reject)).GetDisplayName());
            Assert.Equal("Approve the invoice", Of<MdMethodBase>(nameof(MdMethodBase.Reject)).GetDisplayName());
        }

        [Fact]
        public void OverrideChain_DescriptionOnTheFirstLevel_Used()
        {
            var approve = Of<MdMethodLeaf>(nameof(MdMethodLeaf.Approve));

            Assert.NotNull(approve);
            Assert.Equal(typeof(MdMethodLeaf), approve.EntityType);
            Assert.Equal("Approve the invoice", approve.GetDisplayName());
        }

        [Fact]
        public void KeyWithoutText_FallsBackToTheSplitName()
        {
            Assert.Equal("Archive", Of<MdInvoice>(nameof(MdInvoice.Archive)).GetDisplayName());
        }

        [Fact]
        public void MethodHidingADescribedOne_MetadataThrows()
        {
            var ex = Assert.Throws<InvalidOperationException>(
                () => new DefaultMetadataProvider().GetEntityMetadata(typeof(MdMethodHider)));

            Assert.Contains("Close: hides MdMethodBase.Close with new: rename it, or override a virtual method", ex.Message);
            Assert.Equal(new[] { "Approve", "Close", "Reject" },
                System.Linq.Enumerable.OrderBy(new DefaultMetadataProvider().GetEntityMetadata(typeof(MdMethodLeaf)).Methods.Keys, k => k));
        }
    }
}
