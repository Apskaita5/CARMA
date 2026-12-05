using System;
using System.IO;
using System.Threading.Tasks;
using A5Soft.CARMA.Application.Tests.Fixtures;
using A5Soft.CARMA.Application.Tests.Infrastructure;
using A5Soft.CARMA.Domain;
using Xunit;

namespace A5Soft.CARMA.Application.Tests
{
    public class EntityInvalidationTests
    {
        private static TestAppContext Context(bool remote, Func<PortalCall, object> respond = null)
        {
            var context = new TestAppContext(remote);
            context.Portal.Respond = respond ?? (call => call.Args.Length > 0 ? call.Args[0] : null);
            return context;
        }

        private static void KeepClientValues(TestAppContext context)
        {
            context.Cache.Set(typeof(ClientLookup), "clients", TimeSpan.FromMinutes(10), context.Cache.Version, typeof(Client));
            context.Cache.Set(typeof(ContactLookup), "contacts", TimeSpan.FromMinutes(10), context.Cache.Version, typeof(ContactPerson));
            context.Cache.Set(typeof(InvoiceSummary), "summary", TimeSpan.FromMinutes(10), context.Cache.Version);
        }

        private static void KeepSettingsValues(TestAppContext context)
        {
            context.Cache.Set(typeof(TaxSettingsView), "view", TimeSpan.FromMinutes(10), context.Cache.Version, typeof(TaxSettings));
            context.Cache.Set(typeof(TaxRateLookup), "rates", TimeSpan.FromMinutes(10), context.Cache.Version, typeof(TaxRate));
            context.Cache.Set(typeof(string), "brackets", TimeSpan.FromMinutes(10), context.Cache.Version, typeof(TaxBracket));
        }

        private static bool Has(TestAppContext context, Type key) => context.Cache.TryGet(key, out string _);

        private static Task Run(string change, TestAppContext context)
        {
            switch (change)
            {
                case "create": return new CreateClient(context).CreateAsync(new Client(context));
                case "update": return new UpdateClient(context).UpdateAsync(new Client(context));
                case "delete": return new DeleteClient(context).DeleteAsync(new DomainEntityIdentity<Client>("c1"));
                default: throw new ArgumentOutOfRangeException(nameof(change));
            }
        }

        [Theory]
        [InlineData("create")]
        [InlineData("update")]
        [InlineData("delete")]
        public async Task EntityChanged_ItsAndItsChildrensValuesDropped(string change)
        {
            var context = Context(true);
            KeepClientValues(context);

            await Run(change, context);

            Assert.False(Has(context, typeof(ClientLookup)));
            Assert.False(Has(context, typeof(ContactLookup)));
            Assert.True(Has(context, typeof(InvoiceSummary)));
        }

        [Fact]
        public async Task SingletonUpdated_ItsAndItsChildrensValuesDropped()
        {
            var context = Context(true);
            KeepSettingsValues(context);

            await new UpdateTaxSettings(context).UpdateAsync(new TaxSettings(context));

            Assert.False(Has(context, typeof(TaxSettingsView)));
            Assert.False(Has(context, typeof(TaxRateLookup)));
            Assert.False(Has(context, typeof(string)));
        }

        [Theory]
        [InlineData("create")]
        [InlineData("update")]
        [InlineData("delete")]
        public async Task FailedOnTheWayBack_ValuesStillDropped(string change)
        {
            var thrown = new IOException("The connection was reset.");
            var context = Context(true, call => thrown);
            KeepClientValues(context);

            Assert.Same(thrown, await Assert.ThrowsAsync<IOException>(() => Run(change, context)));
            Assert.False(Has(context, typeof(ClientLookup)));
        }

        [Fact]
        public async Task SingletonFailedOnTheWayBack_ValuesStillDropped()
        {
            var context = Context(true, call => new IOException("The connection was reset."));
            KeepSettingsValues(context);

            await Assert.ThrowsAsync<IOException>(() => new UpdateTaxSettings(context).UpdateAsync(new TaxSettings(context)));

            Assert.False(Has(context, typeof(TaxRateLookup)));
        }

        [Fact]
        public async Task BusinessException_ValuesDropped_ExceptionThrown()
        {
            var thrown = new BusinessException("The client is in use.");
            var context = Context(true, call => thrown);
            KeepClientValues(context);

            Assert.Same(thrown, await Assert.ThrowsAsync<BusinessException>(() => Run("delete", context)));
            Assert.False(Has(context, typeof(ClientLookup)));
        }

        [Fact]
        public async Task OverrideCallingTheBase_DropsItsOwnAndTheDefaults()
        {
            var context = Context(true);
            KeepClientValues(context);

            await new UpdateClientWithExtra(context).UpdateAsync(new Client(context));

            Assert.False(Has(context, typeof(ClientLookup)));
            Assert.False(Has(context, typeof(ContactLookup)));
            Assert.False(Has(context, typeof(InvoiceSummary)));
        }

        [Fact]
        public async Task OverrideWithoutTheBase_DropsItsOwnOnly()
        {
            var context = Context(true);
            KeepClientValues(context);

            await new UpdateClientNoBase(context).UpdateAsync(new Client(context));

            Assert.True(Has(context, typeof(ClientLookup)));
            Assert.False(Has(context, typeof(InvoiceSummary)));
        }

        [Fact]
        public async Task LocalRun_SameInvalidation()
        {
            var context = Context(false);
            KeepClientValues(context);

            await Run("create", context);

            Assert.False(Has(context, typeof(ClientLookup)));
            Assert.False(Has(context, typeof(ContactLookup)));
        }

        [Fact]
        public async Task Version_HigherAfterTheChange()
        {
            var context = Context(true);
            var before = context.Cache.Version;

            await Run("update", context);

            Assert.True(context.Cache.Version > before);
        }
    }
}
