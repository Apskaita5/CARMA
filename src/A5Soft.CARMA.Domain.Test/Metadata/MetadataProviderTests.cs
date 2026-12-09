using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Metadata
{
    public class MetadataProviderTests
    {
        [Fact]
        public void GetEntityMetadata_TwoProviders_SameCachedInstance()
        {
            var first = new DefaultMetadataProvider().GetEntityMetadata(typeof(MdInvoice));
            var second = new DefaultMetadataProvider().GetEntityMetadata<MdInvoice>();

            Assert.Same(first, second);
        }

        [Fact]
        public void GetEntityMetadata_ConventionViolation_ThrowsEveryTime()
        {
            var provider = new DefaultMetadataProvider();

            var first = Assert.Throws<InvalidOperationException>(() => provider.GetEntityMetadata(typeof(MdBadDataKind)));
            var second = Assert.Throws<InvalidOperationException>(() => provider.GetEntityMetadata(typeof(MdBadDataKind)));

            Assert.Contains("Metadata of " + typeof(MdBadDataKind).FullName, first.Message);
            Assert.Contains("declares data kind Email, which is not compatible with its type Int32", first.Message);
            Assert.Equal(first.Message, second.Message);
        }

        [Fact]
        public void GetEnumMetadata_EnumAndNullableEnum_SameInstance()
        {
            var provider = new DefaultMetadataProvider();

            Assert.Same(provider.GetEnumMetadata(typeof(MdColor)), provider.GetEnumMetadata(typeof(MdColor?)));
            Assert.Same(provider.GetEnumMetadata(typeof(MdColor)), provider.GetEnumMetadata<MdColor>());
        }

        [Fact]
        public void GetEnumMetadata_NotAnEnum_ThrowsArgumentException()
        {
            var ex = Assert.Throws<ArgumentException>(() => new DefaultMetadataProvider().GetEnumMetadata(typeof(int)));

            Assert.Contains("System.Int32 is not an enum type", ex.Message);
        }

        [Fact]
        public void GetUseCaseMetadata_Described_TextsFromResources()
        {
            var provider = new DefaultMetadataProvider();
            var metadata = provider.GetUseCaseMetadata(typeof(IMdApproveUseCase));
            var undescribed = provider.GetUseCaseMetadata<IMdUndescribedUseCase>();

            Assert.Equal("Approve", metadata.GetButtonTitle());
            Assert.Equal("Approve invoices", metadata.GetMenuTitle());
            Assert.Equal("Approve the invoice?", metadata.GetConfirmationQuestion());
            Assert.Equal(string.Empty, metadata.GetBulkConfirmationQuestion());
            Assert.Equal(string.Empty, metadata.GetHelpUri());
            Assert.Equal("I Md Undescribed Use Case", undescribed.GetButtonTitle());
            Assert.Equal("Reports", provider.GetMenuText(typeof(IMdApproveUseCase), "Reports"));
            Assert.Null(provider.GetMenuText(typeof(IMdApproveUseCase), "Unknown"));
        }

        [Fact]
        public void GetEntityMetadata_ConcurrentFirstRequests_OneInstance()
        {
            var results = new ConcurrentBag<IEntityMetadata>();

            Parallel.For(0, 50, _ => results.Add(new DefaultMetadataProvider().GetEntityMetadata(typeof(MdKinds))));

            Assert.Equal(50, results.Count);
            Assert.Single(results.Distinct());
        }

        [Fact]
        public void EnsureConfigured_AssemblyWithoutResources_ThrowsNamingTheAssembly()
        {
            var assembly = TestAssemblies.WithResources();

            var ex = Assert.Throws<InvalidOperationException>(() => ResourceResolver.EnsureConfigured(assembly));

            Assert.Contains($"Assembly {assembly.GetName().Name} declares display texts by resource keys, but no resources",
                ex.Message);
            Assert.Equal(ex.Message, ResourceResolver.GetConfigurationError(assembly));
        }

        [Fact]
        public void EnsureConfigured_ResourceTypeWithoutManager_ThrowsNamingTheType()
        {
            var assembly = TestAssemblies.WithResources(typeof(ResourcesWithoutManager));

            var ex = Assert.Throws<InvalidOperationException>(() => ResourceResolver.EnsureConfigured(assembly));

            Assert.Contains($"Resource type {typeof(ResourcesWithoutManager).FullName} declared by assembly", ex.Message);
            Assert.Contains("has no static ResourceManager property", ex.Message);
        }

        [Fact]
        public void Provider_NullArguments_ThrowArgumentNullException()
        {
            var provider = new DefaultMetadataProvider();

            Assert.Throws<ArgumentNullException>(() => provider.GetEntityMetadata(null));
            Assert.Throws<ArgumentNullException>(() => provider.GetUseCaseMetadata(null));
            Assert.Throws<ArgumentNullException>(() => provider.GetEnumMetadata(null));
            Assert.Throws<ArgumentNullException>(() => provider.GetMenuText(null, "Reports"));
        }

        [Fact]
        public void GetEntityMetadata_Interface_InheritedPropertiesAfterOwn()
        {
            var metadata = new DefaultMetadataProvider().GetEntityMetadata(typeof(IMdChildEntity));

            Assert.Equal(new[] { "Own", "Inherited" }, metadata.PropertyNames);
            Assert.Equal(typeof(IMdBaseEntity), metadata.GetPropertyMetadata("Inherited").DeclaringType);
        }
    }
}
