using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    public class ItemCountRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private DomainBindingList<OrderLine> List(int count)
        {
            var result = new DomainBindingList<OrderLine>(_context);
            for (var i = 0; i < count; i++) result.Add(TestData.NewLine(_context));
            return result;
        }

        [Fact]
        public void BelowMin_TooFew()
        {
            Assert.Equal("ItemCount.TooFew:Items:1",
                _context.Message(new CrItems { Items = List(0) }, nameof(CrItems.Items)));
        }

        [Fact]
        public void WithinLimits_Valid()
        {
            Assert.Equal(string.Empty,
                _context.Message(new CrItems { Items = List(2) }, nameof(CrItems.Items)));
        }

        [Fact]
        public void AboveMax_TooMany()
        {
            Assert.Equal("ItemCount.TooMany:Items:2",
                _context.Message(new CrItems { Items = List(3) }, nameof(CrItems.Items)));
        }

        [Fact]
        public void RemovedItemsOfADomainList_NotCounted()
        {
            var basket = new VdBasket(_context);
            basket.Lines.Add(TestData.StoredLine(_context, "1"));
            basket.Lines.Add(TestData.StoredLine(_context, "2"));

            basket.Lines.RemoveAt(0);
            Assert.Equal(string.Empty, _context.Message(basket, nameof(VdBasket.Lines)));

            basket.Lines.RemoveAt(0);
            Assert.Equal(2, basket.Lines.DeletedList.Count);
            Assert.Equal("ItemCount.TooFew:Lines:1", _context.Message(basket, nameof(VdBasket.Lines)));
        }

        [Fact]
        public void NullList_CountsZero()
        {
            Assert.Equal("ItemCount.TooFew:Items:1", _context.Message(new CrItems { Items = null }, nameof(CrItems.Items)));
        }
    }
}
