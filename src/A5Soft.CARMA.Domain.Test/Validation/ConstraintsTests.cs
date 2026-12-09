using System;
using System.Linq;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Validation
{
    public class ConstraintsTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();
        private readonly IValidationEngine _engine;

        public ConstraintsTests()
        {
            _context.WithRule<IVdRightsAllowedRule>(new VdRightsAllowedRule())
                .WithRule<IVdCustomerAllowedRule>(new VdCustomerAllowedRule());
            _engine = _context.Engine(typeof(VdConstraints));
        }

        [Fact]
        public void Required_Error_IsRequired()
        {
            var name = _engine.GetPropertyConstraints(nameof(VdConstraints.Name));

            Assert.True(name.IsRequired);
            Assert.Equal(nameof(VdConstraints.Name), name.PropertyName);
        }

        [Fact]
        public void Required_Warning_NotRequired()
        {
            Assert.False(_engine.GetPropertyConstraints(nameof(VdConstraints.Note)).IsRequired);
        }

        [Fact]
        public void MaxLengthAndMinLength_LengthRange()
        {
            var code = _engine.GetPropertyConstraints(nameof(VdConstraints.Code));

            Assert.Equal(2, code.MinLength);
            Assert.Equal(10, code.MaxLength);
            Assert.False(code.IsRequired);
        }

        [Fact]
        public void MinValueAndMaxValue_ValueRange()
        {
            var qty = _engine.GetPropertyConstraints(nameof(VdConstraints.Qty));

            Assert.Equal(1.0, qty.MinValue);
            Assert.Equal(99.5, qty.MaxValue);
            Assert.Null(qty.MinLength);
        }

        [Fact]
        public void FileExtensionAndMaxFileSize_TypesAndSize()
        {
            Assert.Equal(new[] { FileType.Pdf, FileType.Png },
                _engine.GetPropertyConstraints(nameof(VdConstraints.FileName)).AllowedFileTypes);
            Assert.Equal(2, _engine.GetPropertyConstraints(nameof(VdConstraints.FileSize)).MaxFileSizeMB);
            Assert.Empty(_engine.GetPropertyConstraints(nameof(VdConstraints.Code)).AllowedFileTypes);
        }

        [Fact]
        public void RuleWithEnabledProperty_UnboundExcludes_BoundIncludesWhenEnabled()
        {
            Assert.Null(_engine.GetPropertyConstraints(nameof(VdConstraints.Short)).MaxLength);
            Assert.Null(_engine.GetPropertyConstraints(new VdConstraints { Strict = false }, nameof(VdConstraints.Short))
                .MaxLength);
            Assert.Equal(3, _engine.GetPropertyConstraints(new VdConstraints { Strict = true }, nameof(VdConstraints.Short))
                .MaxLength);
        }

        [Fact]
        public void FlagsEnumAllowedValues_CandidatesExcludeDisallowedBits_WarningsAsIssues()
        {
            var unbound = _engine.GetPropertyConstraints(nameof(VdConstraints.Rights));
            var rights = _engine.GetPropertyConstraints(new VdConstraints(), nameof(VdConstraints.Rights));

            Assert.True(unbound.HasAllowedValues);
            Assert.True(unbound.IsCandidateAllowed(MdRights.Admin));   // unbound: no instance to judge by
            Assert.Equal(new[] { "Read", "Write" }, rights.GetEnumCandidates(MdRights.None).Select(v => v.Name));
            Assert.Equal(new[] { "Read", "Write", "Admin" }, rights.GetEnumCandidates(MdRights.Admin).Select(v => v.Name));
            Assert.False(rights.IsCandidateAllowed(MdRights.Admin));
            Assert.Equal("Allowed:Rights:Write", rights.GetCandidateIssues(MdRights.Write).Single().Description);
            Assert.Equal(RuleSeverity.Warning, rights.GetCandidateIssues(MdRights.Write).Single().Severity);
            Assert.Empty(rights.GetCandidateIssues(MdRights.Read));
            Assert.Throws<InvalidOperationException>(() => rights.FilterCandidates(new[] { MdRights.Read }, null));
        }

        [Fact]
        public void LookupAllowedValues_CandidatesFilteredByTheRule()
        {
            var customer = _engine.GetPropertyConstraints(new VdConstraints(), nameof(VdConstraints.Customer));
            var acme = new TestCustomerLookup("1", "Acme");
            var xenon = new TestCustomerLookup("2", "Xenon");
            var wolf = new TestCustomerLookup("3", "Wolf");

            Assert.Equal(new CustomerLookup[] { acme, wolf },
                customer.FilterCandidates(new CustomerLookup[] { acme, xenon, wolf }, null));
            Assert.Equal(new CustomerLookup[] { acme, xenon, wolf },
                customer.FilterCandidates(new CustomerLookup[] { acme, xenon, wolf }, xenon));
            Assert.Equal("Allowed:Customer:" + wolf, customer.GetCandidateIssues(wolf).Single().Description);
            Assert.Throws<InvalidOperationException>(() => customer.GetEnumCandidates(null));
            Assert.Throws<ArgumentNullException>(() => customer.FilterCandidates<CustomerLookup>(null, null));
        }

        [Fact]
        public void UnboundConstraints_Cached_BoundBuiltPerCall()
        {
            var instance = new VdConstraints();

            Assert.Same(_engine.GetPropertyConstraints(nameof(VdConstraints.Code)),
                _engine.GetPropertyConstraints(nameof(VdConstraints.Code)));
            Assert.NotSame(_engine.GetPropertyConstraints(instance, nameof(VdConstraints.Code)),
                _engine.GetPropertyConstraints(instance, nameof(VdConstraints.Code)));
            Assert.Equal(new[] { nameof(VdConstraints.Strict) },
                _engine.GetPropertyConstraints(nameof(VdConstraints.StrictRights)).AllowedValuesDependOn);
        }

        [Fact]
        public void PropertyWithoutRules_EmptyConstraints()
        {
            var free = _engine.GetPropertyConstraints(nameof(VdConstraints.Free));

            Assert.False(free.IsRequired);
            Assert.Null(free.MaxLength);
            Assert.Null(free.MinValue);
            Assert.Null(free.MaxFileSizeMB);
            Assert.False(free.HasAllowedValues);
            Assert.Empty(free.AllowedValuesDependOn);
            Assert.True(free.IsCandidateAllowed("anything"));
            Assert.Throws<ArgumentException>(() => _engine.GetPropertyConstraints("Unknown"));
        }
    }
}
