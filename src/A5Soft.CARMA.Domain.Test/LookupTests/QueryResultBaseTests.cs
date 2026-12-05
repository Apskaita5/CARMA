using A5Soft.CARMA.Domain.Tests.Fixtures.Lookups;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.LookupTests
{
    public class QueryResultBaseTests
    {
        [Fact]
        public void EntityResult_IdentityConstructor_SetsId()
        {
            Assert.Equal("i1", new InvoiceDetailsMap("I1").Id.Key);
        }

        [Fact]
        public void EntityRow_IdentityConstructor_SetsId()
        {
            Assert.Equal("i1", new InvoiceRowMap("I1", "N1", 100m).Id.Key);
        }

        [Fact]
        public void RepositoryClass_SetsValues_ReadThroughGetters()
        {
            var row = new InvoiceRowMap("i1", "N1", 100m);

            Assert.Equal("N1", row.Number);
            Assert.Equal(100m, row.Total);
            Assert.Equal(21m, row.Vat);
            Assert.Equal(121m, row.Gross);
        }

        [Fact]
        public void BaseCalculateSubtotals_DoesNothing()
        {
            var details = new InvoiceDetailsMap("i1");

            details.CalculateSubtotals();

            Assert.Equal("Ni1", details.Number);
        }

        [Fact]
        public void CalculateSubtotals_Idempotent()
        {
            var summary = new InvoiceSummaryMap(4, 10m);

            summary.CalculateSubtotals();
            var once = summary.Average;
            summary.CalculateSubtotals();

            Assert.Equal(2.5m, once);
            Assert.Equal(once, summary.Average);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("n1")]
        public void RowMatch_NeverThrows_EmptyMatches(string search)
        {
            Assert.True(new InvoiceRowMap("i1", "N1", 1m).Match(search));
            Assert.Equal(string.IsNullOrEmpty(search), new InvoiceRowMap("i2", null, 1m).Match(search));
        }

        [Fact]
        public void SingletonLookup_IsAQueryResultButNoRow()
        {
            Assert.True(typeof(QueryResultBase).IsAssignableFrom(typeof(TaxSettingsView)));
            Assert.False(typeof(QueryResultItemBase).IsAssignableFrom(typeof(TaxSettingsView)));
        }
    }
}
