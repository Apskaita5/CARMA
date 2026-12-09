using System;
using System.Linq;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Validation
{
    public class ValidatePocoTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private static string Describe(BrokenRules rules)
            => string.Join("; ", rules.ToCollection().Select(r => $"{r.Property}={r.Description}").OrderBy(s => s));

        [Fact]
        public void PocoAsItsOwnType_ItsRules()
        {
            var result = _context.ValidationProvider.ValidatePoco(new VdMaxLength { Code = "toolong" });

            Assert.Equal("Code=MaxLength:Code:5", Describe(result));
        }

        [Fact]
        public void PocoPassedAsObject_ItsRules()
        {
            object poco = new VdMaxLength { Code = "toolong" };

            Assert.Equal("Code=MaxLength:Code:5", Describe(_context.ValidationProvider.ValidatePoco(poco)));
        }

        [Fact]
        public void PocoPassedAsInterfaceOrBase_RulesOfTheClassAndInterface()
        {
            IVdNamed asInterface = new VdPocoDerived { Code = "toolong", Name = null, Title = "ab" };
            VdPocoBase asBase = (VdPocoBase)asInterface;

            var expected = "Code=MaxLength:Code:5; Name=Name required; Title=MinLength:Title:3";
            Assert.Equal(expected, Describe(_context.ValidationProvider.ValidatePoco(asInterface)));
            Assert.Equal(expected, Describe(_context.ValidationProvider.ValidatePoco(asBase)));
        }

        [Fact]
        public void NullStringOrStruct_EmptyCollection()
        {
            Assert.Empty(_context.ValidationProvider.ValidatePoco<VdMaxLength>(null).ToCollection());
            Assert.Empty(_context.ValidationProvider.ValidatePoco("text").ToCollection());
            Assert.Empty(_context.ValidationProvider.ValidatePoco(new VdStruct()).ToCollection());
            Assert.Throws<ArgumentNullException>(() => ((IValidationEngineProvider)null).ValidatePoco(new VdMaxLength()));
        }

        [Fact]
        public void PocoStringWithTrailingSpacesOverMaxLength_Broken()
        {
            var result = _context.ValidationProvider.ValidatePoco(new VdMaxLength { Code = "abc   " });

            Assert.Equal("Code=MaxLength:Code:5", Describe(result));
        }
    }
}
