using System;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.CommonRules
{
    // AtLeastOneRequired and NotBothSet
    public class PairRuleTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void AtLeastOneRequired_BothEmpty_Broken()
        {
            Assert.Equal("AtLeastOneRequired:Email:Phone",
                _context.Message(new CrPairs { Email = " ", Phone = null }, nameof(CrPairs.Email)));
        }

        [Fact]
        public void AtLeastOneRequired_OneSet_Valid()
        {
            Assert.Equal(string.Empty, _context.Message(new CrPairs { Email = null, Phone = "123" }, nameof(CrPairs.Email)));
            Assert.Equal(string.Empty, _context.Message(new CrPairs { Email = "a@b.lt", Phone = null }, nameof(CrPairs.Email)));
        }

        [Fact]
        public void AtLeastOneRequired_KeyReferences_KeySemantics()
        {
            Assert.Equal("AtLeastOneRequired:Key:Other Key",
                _context.Message(new CrPairs { Key = null, OtherKey = 0 }, nameof(CrPairs.Key)));
            Assert.Equal(string.Empty, _context.Message(new CrPairs { Key = null, OtherKey = 5 }, nameof(CrPairs.Key)));
        }

        [Fact]
        public void AtLeastOneRequired_OtherPropertyChange_RechecksThisOne()
        {
            var engine = _context.Engine(typeof(CrPairs));
            var poco = new CrPairs();

            Assert.Contains(nameof(CrPairs.Email), engine.GetDependentPropertyNames(nameof(CrPairs.Phone)));
            Assert.Single(engine.GetBrokenRules(poco, nameof(CrPairs.Phone), true));
        }

        [Fact]
        public void NotBothSet_BothSet_Broken()
        {
            Assert.Equal("NotBothSet:Credit:Debit", _context.Message(new CrPairs { Credit = 1, Debit = 2 }, nameof(CrPairs.Credit)));
        }

        [Fact]
        public void NotBothSet_OneSet_Valid()
        {
            Assert.Equal(string.Empty, _context.Message(new CrPairs { Credit = 1, Debit = 0 }, nameof(CrPairs.Credit)));
        }

        [Fact]
        public void NotBothSet_NegativeNumberCountsAsSet()
        {
            Assert.Equal("NotBothSet:Credit:Debit", _context.Message(new CrPairs { Credit = 1, Debit = -1 }, nameof(CrPairs.Credit)));
        }

        [Fact]
        public void NotBothSet_ValueRoundingToZero_Unset()
        {
            Assert.Equal(string.Empty, _context.Message(new CrPairs { Credit = 0.001m, Debit = 1 }, nameof(CrPairs.Credit)));
        }

        [Fact]
        public void NotBothSet_EmptyGuidThatIsNoKey_CountsAsSet()
        {
            Assert.Equal("NotBothSet:Plain:Plain Ref",
                _context.Message(new CrPairs { Plain = Guid.Empty, PlainRef = Guid.Empty }, nameof(CrPairs.Plain)));
        }
    }
}
