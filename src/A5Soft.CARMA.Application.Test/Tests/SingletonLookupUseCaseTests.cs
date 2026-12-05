using System;
using System.Threading;
using System.Threading.Tasks;
using A5Soft.CARMA.Application.Authorization.Authorizers;
using A5Soft.CARMA.Application.Tests.Fixtures;
using A5Soft.CARMA.Application.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Application.Tests
{
    public class SingletonLookupUseCaseTests
    {
        [Fact]
        public async Task Local_AuthorizesThenFetches_NothingKept()
        {
            var context = new TestAppContext();
            var useCase = new GetTaxSettingsView(context);

            var result = await useCase.FetchAsync();

            Assert.Equal(new[] { "A" }, result.Codes);
            Assert.Equal(1, useCase.Fetches);
            Assert.Contains(typeof(GetTaxSettingsView), context.Authorization.Requested);
            Assert.False(context.Cache.TryGet(typeof(TaxSettingsView), out TaxSettingsView _));
        }

        [Fact]
        public async Task Local_NotAuthorized_NotFetched()
        {
            var context = new TestAppContext();
            context.Authorization.Deny = true;
            var useCase = new GetTaxSettingsView(context);

            await Assert.ThrowsAsync<NotAuthorizedException>(() => useCase.FetchAsync());
            Assert.Equal(0, useCase.Fetches);
        }

        [Fact]
        public async Task Local_Null_Throws()
        {
            var useCase = new GetTaxSettingsView(new TestAppContext()) { Result = () => null };

            await Assert.ThrowsAsync<InvalidOperationException>(() => useCase.FetchAsync());
        }

        [Fact]
        public async Task Remote_FetchedOnce_ThenFromTheCache()
        {
            var context = new TestAppContext(true);
            context.Portal.Respond = call => new TaxSettingsViewMap("R");
            var useCase = new GetTaxSettingsView(context);

            var first = await useCase.FetchAsync();
            var second = await useCase.FetchAsync();

            var call = Assert.Single(context.Portal.Calls);
            Assert.Equal(typeof(GetTaxSettingsView), call.UseCaseType);
            Assert.Same(first, second);
            Assert.Equal(0, useCase.Fetches);
        }

        [Fact]
        public async Task Remote_LifetimeFromTheAttribute()
        {
            var context = new TestAppContext(true);
            context.Portal.Respond = call => new TaxSettingsViewMap("R");
            var useCase = new GetTaxSettingsView(context);
            await useCase.FetchAsync();

            context.Cache.Now = context.Cache.Now.AddMinutes(14);
            await useCase.FetchAsync();
            Assert.Single(context.Portal.Calls);

            context.Cache.Now = context.Cache.Now.AddMinutes(1);
            await useCase.FetchAsync();
            Assert.Equal(2, context.Portal.Calls.Count);
        }

        [Fact]
        public async Task Remote_NoAttribute_TheDefaultLifetime()
        {
            var context = new TestAppContext(true);
            context.Portal.Respond = call => new PlainTaxViewMap("R");
            var useCase = new GetPlainTaxView(context);
            await useCase.FetchAsync();

            context.Cache.Now = context.Cache.Now.Add(context.Cache.DefaultLifetime).AddTicks(-1);
            await useCase.FetchAsync();
            Assert.Single(context.Portal.Calls);

            context.Cache.Now = context.Cache.Now.AddTicks(1);
            await useCase.FetchAsync();
            Assert.Equal(2, context.Portal.Calls.Count);
        }

        [Fact]
        public async Task Remote_SingletonUpdated_FetchedAgain()
        {
            var context = new TestAppContext(true);
            var useCase = new GetTaxSettingsView(context);
            context.Portal.Respond = call => new TaxSettingsViewMap("R");
            await useCase.FetchAsync();

            context.Portal.Respond = call => call.Args.Length == 1 ? call.Args[0] : new TaxSettingsViewMap("R2");
            await new UpdateTaxSettings(context).UpdateAsync(new TaxSettings(context));
            context.Portal.Respond = call => new TaxSettingsViewMap("R2");
            var after = await useCase.FetchAsync();

            Assert.Equal(new[] { "R2" }, after.Codes);
            Assert.Equal(3, context.Portal.Calls.Count);
        }

        [Fact]
        public async Task Remote_DroppedWhileFetching_NotKept()
        {
            var context = new TestAppContext(true);
            var useCase = new GetTaxSettingsView(context);
            context.Portal.HoldNext = true;

            var fetch = useCase.FetchAsync();
            context.Cache.InvalidateEntity(typeof(TaxSettings));
            context.Portal.Held.SetResult(new TaxSettingsViewMap("old"));

            Assert.Equal(new[] { "old" }, (await fetch).Codes);
            Assert.False(context.Cache.TryGet(typeof(TaxSettingsView), out TaxSettingsView _));
        }

        [Fact]
        public void ResultMetadata_OfTheResult()
        {
            var metadata = new GetTaxSettingsView(new TestAppContext()).GetResultMetadata();

            Assert.Equal(typeof(TaxSettingsView), metadata.EntityType);
        }

        [Fact]
        public async Task Remote_CancelledToken_PassedOn_NothingKept()
        {
            var context = new TestAppContext(true);
            context.Portal.Respond = call => new TaxSettingsViewMap("R");
            var useCase = new GetTaxSettingsView(context);
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => useCase.FetchAsync(cancellation.Token));

            Assert.Equal(cancellation.Token, Assert.Single(context.Portal.Calls).Token);
            Assert.False(context.Cache.TryGet(typeof(TaxSettingsView), out TaxSettingsView _));
        }
    }
}
