using System;
using A5Soft.CARMA.Domain.IoC;
using A5Soft.CARMA.Domain.Tests.Fixtures.Helpers;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Helpers
{
    public class IoCDescriptorTests
    {
        [Fact]
        public void ExternalServiceDescriptor_InvalidImplementation_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ExternalServiceDescriptor(typeof(RfOtherService), typeof(IRfService),
                ServiceLifetime.Scoped, BuildConfiguration.Server));
            Assert.Throws<ArgumentException>(() => new ExternalServiceDescriptor(typeof(RfAbstractService), typeof(IRfService),
                ServiceLifetime.Scoped, BuildConfiguration.Server));
            Assert.Throws<ArgumentNullException>(() => new ExternalServiceDescriptor(null, typeof(IRfService),
                ServiceLifetime.Scoped, BuildConfiguration.Server));

            var withoutInterface = new ExternalServiceDescriptor(typeof(RfService), null, ServiceLifetime.Singleton,
                BuildConfiguration.Any, allowMultipleImplementations: true);
            Assert.False(withoutInterface.AllowMultipleImplementations);
            Assert.True(new ExternalServiceDescriptor(typeof(RfService), typeof(IRfService), ServiceLifetime.Transient,
                BuildConfiguration.Client, true).AllowMultipleImplementations);
        }

        [Fact]
        public void UnmanagedAssemblyDescriptor_PathRequired_Trimmed()
        {
            Assert.Throws<ArgumentNullException>(() => new UnmanagedAssemblyDescriptor(" ", BuildConfiguration.Server));
            Assert.Equal("native/lib.dll", new UnmanagedAssemblyDescriptor(" native/lib.dll ", BuildConfiguration.Server).Path);
        }
    }
}
