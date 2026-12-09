using System;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Metadata
{
    [Collection("Culture")]
    public class LookupDisplayTests
    {
        [Fact]
        public void LookupDisplay_SelectedTextAndListMembers()
        {
            var display = new DefaultMetadataProvider().GetEntityMetadata(typeof(MdCustomerLookup)).LookupDisplay;
            var colorDisplay = new DefaultMetadataProvider().GetEntityMetadata(typeof(MdColorLookup)).LookupDisplay;

            Assert.Equal("Name", display.SelectedMember);
            Assert.Equal(new[] { "Code", "Name" }, display.ListMembers);
            Assert.Equal("Acme Ltd", display.GetSelectedText(new MdCustomerLookup("c1", "ACME", "Acme Ltd")));
            Assert.Equal(string.Empty, display.GetSelectedText(new MdCustomerLookup("c1", "ACME", null)));
            Assert.Equal(string.Empty, display.GetSelectedText(null));
            using (new CultureScope("en-US"))
                Assert.Equal("Red colour", colorDisplay.GetSelectedText(new MdColorLookup("c2", MdColor.Red)));
        }

        [Fact]
        public void LookupDisplay_UnknownMember_MetadataThrows()
        {
            var ex = Assert.Throws<InvalidOperationException>(
                () => new DefaultMetadataProvider().GetEntityMetadata(typeof(MdBadLookup)));

            Assert.Contains("[LookupDisplay] names Title, which is not a public property with metadata", ex.Message);
        }

        [Fact]
        public void LookupWithoutLookupDisplay_ToStringOfTheLookup()
        {
            var display = new DefaultMetadataProvider().GetEntityMetadata(typeof(MdPlainLookup)).LookupDisplay;

            Assert.Null(display.SelectedMember);
            Assert.Empty(display.ListMembers);
            Assert.Equal("lookup p1", display.GetSelectedText(new MdPlainLookup("p1")));
            Assert.Null(new DefaultMetadataProvider().GetEntityMetadata(typeof(MdInvoice)).LookupDisplay);
        }
    }
}
