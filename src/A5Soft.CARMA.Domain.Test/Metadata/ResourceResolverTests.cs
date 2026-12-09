using System;
using System.Globalization;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Metadata
{
    [Collection("Culture")]
    public class ResourceResolverTests
    {
        private static readonly System.Reflection.Assembly TestAssembly = typeof(TestResources).Assembly;

        [Fact]
        public void Resolve_KeyInTheFirstResourceType_ItsText()
        {
            using (new CultureScope("en-US"))
                Assert.Equal("Invoice", ResourceResolver.Resolve(TestAssembly, "Invoice", "NameForOld"));
        }

        [Fact]
        public void Resolve_KeyOnlyInTheSecond_TheSecondsText()
        {
            Assert.Equal("Host only", ResourceResolver.Resolve(TestAssembly, "HostOnly", "Name"));
        }

        [Fact]
        public void Resolve_SameKeyInBoth_LowerOrderWins()
        {
            var sources = ResourceResolver.GetResourceSources(TestAssembly);

            Assert.Equal("Plugin text", ResourceResolver.Resolve(TestAssembly, "Shared", "Name"));
            Assert.Equal(new[] { typeof(TestResources), typeof(HostTestResources) },
                new[] { sources[0].Key, sources[1].Key });
        }

        [Fact]
        public void Resolve_KeyInNoResourceType_Null()
        {
            Assert.Null(ResourceResolver.Resolve(TestAssembly, "Unknown", "Name"));
            Assert.Null(ResourceResolver.Resolve(TestAssembly, "Invoice", "Unknown"));
        }

        [Fact]
        public void Resolve_BlankKey_NullWithoutLookup()
        {
            // a blank key is not looked up: not even an assembly without resources is checked
            var unconfigured = TestAssemblies.WithResources();

            Assert.Null(ResourceResolver.Resolve(TestAssembly, " ", "Name"));
            Assert.Null(ResourceResolver.Resolve(unconfigured, null, "Name"));
            Assert.Throws<InvalidOperationException>(() => ResourceResolver.Resolve(unconfigured, "Invoice", "Name"));
        }

        [Fact]
        public void GetEntryNames_NonStringEntry_Skipped()
        {
            var names = ResourceResolver.GetEntryNames(TestResources.ResourceManager);

            Assert.Contains("Invoice_NameForNew", names);
            Assert.DoesNotContain("Picture_Name", names);
            Assert.Throws<ArgumentNullException>(() => ResourceResolver.GetEntryNames(null));
            Assert.Equal("Invoice_NameForNew", ResourceResolver.ComposeKey("Invoice", "NameForNew"));
        }

        [Fact]
        public void CultureFallback_SpecificToNeutralLanguage_AndIsDefined()
        {
            using (new CultureScope("lt-LT")) Assert.Equal("Lietuviškai", ResourceResolver.Resolve(TestAssembly, "Lang", "Name"));
            using (new CultureScope("de-DE")) Assert.Equal("English", ResourceResolver.Resolve(TestAssembly, "Lang", "Name"));
            using (new CultureScope("lt-LT"))
                Assert.Equal("https://help.example/invoice", ResourceResolver.Resolve(TestAssembly, "Invoice", "HelpUri"));
            Assert.True(ResourceResolver.IsDefined(TestAssembly, "Lang", "Name", CultureInfo.GetCultureInfo("lt-LT")));
            Assert.False(ResourceResolver.IsDefined(TestAssembly, "Invoice", "HelpUri", CultureInfo.GetCultureInfo("lt-LT")));
            Assert.True(ResourceResolver.IsDefined(TestAssembly, "Invoice", "HelpUri", CultureInfo.GetCultureInfo("de-DE")));
            Assert.True(ResourceResolver.IsDefined(TestAssembly, "Invoice", "HelpUri", CultureInfo.InvariantCulture));
        }

        [Fact]
        public void ResourcesOfOneAssembly_NotUsedForAnother()
        {
            var other = TestAssemblies.WithResources(typeof(OtherAssemblyResources));

            Assert.Equal("Other assembly text", ResourceResolver.Resolve(other, "Other", "Name"));
            Assert.Null(ResourceResolver.Resolve(other, "Invoice", "NameForOld"));
            Assert.Null(ResourceResolver.Resolve(TestAssembly, "Other", "Name"));
            Assert.Null(ResourceResolver.GetConfigurationError(other));
        }
    }
}
