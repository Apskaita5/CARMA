using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using A5Soft.CARMA.Application.Tests.Fixtures;
using A5Soft.CARMA.Application.Tests.Infrastructure;
using A5Soft.CARMA.Domain;
using Xunit;

namespace A5Soft.CARMA.Application.Tests
{
    public class QueryUseCaseTests
    {
        [Fact]
        public async Task Local_ValidResults_ReturnedAsTheyAre_NothingKept()
        {
            var context = new TestAppContext();
            var summary = new InvoiceSummaryMap(3);
            var rows = new List<InvoiceRow> { new InvoiceRowMap("i1") };

            Assert.Same(summary, await new GetSummary(context) { Result = () => summary }.QueryAsync());
            Assert.Same(summary, await new FindSummary(context) { Result = () => summary }.QueryAsync("x"));
            Assert.Same(rows, await new ListInvoices(context) { Result = () => rows }.QueryAsync());
            Assert.Same(rows, await new FindInvoices(context) { Result = () => rows }.QueryAsync("x"));
            Assert.False(context.Cache.TryGet(typeof(InvoiceSummary), out InvoiceSummary _));
        }

        [Fact]
        public async Task SingleResult_Null_Throws()
        {
            var context = new TestAppContext();

            var single = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new GetSummary(context) { Result = () => null }.QueryAsync());
            var withCriteria = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new FindSummary(context) { Result = () => null }.QueryAsync("x"));

            Assert.Contains(nameof(GetSummary), single.Message);
            Assert.Contains("business exception", single.Message);
            Assert.Contains(nameof(FindSummary), withCriteria.Message);
        }

        [Fact]
        public async Task ListResult_Null_Throws()
        {
            var context = new TestAppContext();

            var list = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new ListInvoices(context) { Result = () => null }.QueryAsync());
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new FindInvoices(context) { Result = () => null }.QueryAsync("x"));

            Assert.Contains("empty list", list.Message);
        }

        [Fact]
        public async Task ListResult_Empty_Returned()
        {
            var context = new TestAppContext();

            Assert.Empty(await new ListInvoices(context) { Result = () => new List<InvoiceRow>() }.QueryAsync());
            Assert.Empty(await new FindInvoices(context) { Result = () => new List<InvoiceRow>() }.QueryAsync("x"));
        }

        [Fact]
        public async Task ListResult_NullRow_Throws_NamingTheIndex()
        {
            var context = new TestAppContext();
            List<InvoiceRow> WithNull() => new List<InvoiceRow> { new InvoiceRowMap("i1"), new InvoiceRowMap("i2"), null };

            var list = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new ListInvoices(context) { Result = WithNull }.QueryAsync());
            var withCriteria = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new FindInvoices(context) { Result = WithNull }.QueryAsync("x"));

            Assert.Contains("at 2", list.Message);
            Assert.Contains("at 2", withCriteria.Message);
        }

        [Fact]
        public async Task NullCriteria_Throws_BeforeAnyRun()
        {
            var context = new TestAppContext(true);

            await Assert.ThrowsAsync<ArgumentNullException>(() => new FindSummary(context).QueryAsync(null));
            await Assert.ThrowsAsync<ArgumentNullException>(() => new FindInvoices(context).QueryAsync(null));
            Assert.Empty(context.Portal.Calls);
        }

        [Fact]
        public async Task Remote_CalledEachTime_NeverKept_CriteriaPassed()
        {
            var context = new TestAppContext(true);
            context.Portal.Respond = call => new InvoiceSummaryMap(1);
            var useCase = new FindSummary(context);

            await useCase.QueryAsync("abc");
            await useCase.QueryAsync("abc");

            Assert.Equal(2, context.Portal.Calls.Count);
            Assert.Equal("abc", context.Portal.Calls[0].Args[0]);
            Assert.False(context.Cache.TryGet(typeof(InvoiceSummary), out InvoiceSummary _));
        }

        [Fact]
        public async Task BusinessException_PassedThroughUnchanged()
        {
            var thrown = new BusinessException("No such invoice.");
            var useCase = new GetSummary(new TestAppContext()) { Result = () => throw thrown };

            Assert.Same(thrown, await Assert.ThrowsAsync<BusinessException>(() => useCase.QueryAsync()));
        }
    }
}
