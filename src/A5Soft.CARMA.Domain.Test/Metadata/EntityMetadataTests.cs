using System;
using System.Linq;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Metadata
{
    [Collection("Culture")]
    public class EntityMetadataTests : IDisposable
    {
        // the texts asserted without a scope of their own are the English ones, whatever the machine's culture
        private readonly CultureScope _culture = new CultureScope("en-US");

        public void Dispose() => _culture.Dispose();

        private static IEntityMetadata Of(Type type) => new DefaultMetadataProvider().GetEntityMetadata(type);

        [Fact]
        public void ClassDescription_TextsFromResources_PerCulture()
        {
            var metadata = Of(typeof(MdInvoice));

            using (new CultureScope("en-US"))
            {
                Assert.Equal("New invoice", metadata.GetDisplayNameForNew());
                Assert.Equal("Invoice", metadata.GetDisplayNameForOld());
                Assert.Equal("https://help.example/invoice", metadata.GetHelpUri());
            }
            using (new CultureScope("lt-LT"))
            {
                Assert.Equal("Nauja sąskaita", metadata.GetDisplayNameForNew());
                Assert.Equal("Sąskaita", metadata.GetDisplayNameForOld());
                Assert.Equal("https://help.example/invoice", metadata.GetHelpUri());
            }
        }

        [Fact]
        public void NoClassDescription_TypeNameSplitByCamelCase()
        {
            var metadata = Of(typeof(MdPlainOrderLine));

            Assert.Equal("Md Plain Order Line", metadata.GetDisplayNameForNew());
            Assert.Equal("Md Plain Order Line", metadata.GetDisplayNameForOld());
            Assert.Equal(string.Empty, metadata.GetHelpUri());
            Assert.Equal("Product Code", metadata.GetPropertyMetadata("ProductCode").GetDisplayName());
        }

        [Fact]
        public void PropertyNames_ByDisplayOrderThenDeclaration()
        {
            Assert.Equal(new[] { "Date", "Number", "Total", "CustomerName" }, Of(typeof(MdInvoice)).PropertyNames);
        }

        [Fact]
        public void IgnorePropertyMetadata_AbsentFromProperties_ListedAsIgnored()
        {
            var metadata = Of(typeof(MdInvoice));

            Assert.False(metadata.Properties.ContainsKey("Hidden"));
            Assert.Null(metadata.GetPropertyMetadata("Hidden"));
            Assert.Contains("Hidden", metadata.IgnoredPropertyNames);
            Assert.True(metadata.HasProperty("Hidden"));
        }

        [Fact]
        public void StaticNonPublicAndIndexerProperties_Absent()
        {
            var metadata = Of(typeof(MdInvoice));

            Assert.False(metadata.Properties.ContainsKey("StaticText"));
            Assert.False(metadata.Properties.ContainsKey("InternalText"));
            Assert.False(metadata.Properties.ContainsKey("Item"));
            Assert.Contains("InternalText", metadata.IgnoredPropertyNames);
            Assert.False(metadata.HasProperty("StaticText"));
            Assert.False(metadata.HasProperty(null));
        }

        [Fact]
        public void Methods_PublicInstanceDescribedOnly_OverloadsOnce()
        {
            var metadata = Of(typeof(MdInvoice));

            Assert.Equal(new[] { "Approve", "Archive" }, metadata.Methods.Keys.OrderBy(k => k));
            Assert.Equal("Approve the invoice", metadata.Methods["Approve"].GetDisplayName());
            Assert.Equal(typeof(MdInvoice), metadata.Methods["Approve"].EntityType);
        }

        [Fact]
        public void ClassDescription_OnBaseClass_NotInherited_FromDomainInterface_Used()
        {
            Assert.Equal("Md Derived From Described", Of(typeof(MdDerivedFromDescribed)).GetDisplayNameForNew());
            Assert.Equal("New described", Of(typeof(MdDescribedByInterface)).GetDisplayNameForNew());
            Assert.Equal("Described", Of(typeof(MdDescribedByInterface)).GetDisplayNameForOld());
        }

        [Fact]
        public void ClassDescription_FromTwoUnrelatedInterfaces_Throws()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => Of(typeof(MdAmbiguousDescription)));

            Assert.Contains("inherits [ClassDescription] from unrelated interfaces (IMdDescribedA, IMdDescribedB): " +
                "declare its own", ex.Message);
        }

        [Fact]
        public void GetPropertyMetadata_UnknownOrNullName_Null()
        {
            var metadata = Of(typeof(MdInvoice));

            Assert.Null(metadata.GetPropertyMetadata("Unknown"));
            Assert.Null(metadata.GetPropertyMetadata(null));
            Assert.Null(metadata.GetPropertyMetadata("number"));
        }

        [Fact]
        public void WriteOnlyProperty_Own_ThrowsWithShapeMessage()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => Of(typeof(MdWriteOnly)));

            Assert.Contains("Code: has a public setter but no public getter: use a method to pass a value in", ex.Message);
            Assert.DoesNotContain("must be readable", ex.Message);
        }

        [Fact]
        public void WriteOnlyProperty_InBaseClass_ThrowsNamingTheBase()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => Of(typeof(MdWriteOnlyDerived)));

            Assert.Contains("Code: has a public setter but no public getter (declared by MdWriteOnlyBase)", ex.Message);
        }

        [Fact]
        public void PropertyHiddenWithNew_ClassAndInterface_Throw()
        {
            var classEx = Assert.Throws<InvalidOperationException>(() => Of(typeof(MdHidingClass)));
            var interfaceEx = Assert.Throws<InvalidOperationException>(() => Of(typeof(IMdHiding)));

            Assert.Contains("Code: hides MdHiddenBase.Code with new: rename it, or override a virtual property",
                classEx.Message);
            Assert.Contains("Code: hides IMdHiddenBase.Code with new", interfaceEx.Message);
        }
    }
}
