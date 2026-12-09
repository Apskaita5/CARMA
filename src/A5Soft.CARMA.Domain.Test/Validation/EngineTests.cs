using System;
using System.Linq;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Validation
{
    public class EngineTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private static string Describe(System.Collections.Generic.IEnumerable<BrokenRule> rules)
            => string.Join("; ", rules.Select(r => $"{r.Property}={r.Description}/{r.Severity}"));

        [Fact]
        public void GetBrokenRules_Property_OnlyItsRules()
        {
            var poco = new VdPoco { Name = null, Min = 5, Max = 1 };

            var result = _context.Engine(typeof(VdPoco)).GetBrokenRules(poco, nameof(VdPoco.Name), false);

            Assert.Equal("Name=Name required/Error", Describe(result));
            Assert.Equal(typeof(TestRequiredRule).FullName, result.Single().RuleName);
        }

        [Fact]
        public void GetBrokenRules_IncludeDependentProps_AlsoDependentRules()
        {
            var poco = new VdPoco { Name = "n", Min = 5, Max = 1, CheckCode = true };
            var engine = _context.Engine(typeof(VdPoco));

            Assert.Equal("Max=Max > Min/Error", Describe(engine.GetBrokenRules(poco, nameof(VdPoco.Min), true)));
            Assert.Empty(engine.GetBrokenRules(poco, nameof(VdPoco.Min), false));
            Assert.Equal("Code=Code required/Error",
                Describe(engine.GetBrokenRules(poco, nameof(VdPoco.CheckCode), true)));
        }

        [Fact]
        public void GetDependentPropertyNames_ReverseMapOfRelatedProperties()
        {
            var engine = _context.Engine(typeof(VdPoco));

            Assert.Equal(new[] { "Max" }, engine.GetDependentPropertyNames(nameof(VdPoco.Min)));
            Assert.Equal(new[] { "Alias", "Code" }, engine.GetDependentPropertyNames(nameof(VdPoco.CheckCode)).OrderBy(n => n));
            Assert.Empty(engine.GetDependentPropertyNames(nameof(VdPoco.Max)));
            Assert.Throws<ArgumentNullException>(() => engine.GetDependentPropertyNames(" "));
        }

        [Fact]
        public void PropertyRuleNamingAnUnknownRelatedProperty_MetadataThrows()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => _context.Engine(typeof(VdUnknownRelated)));

            Assert.Contains("Name: [Required] names related property Nope, which is not a property of the type with metadata",
                ex.Message);
        }

        [Fact]
        public void GetAllBrokenRules_PropertyAndEntityRules()
        {
            _context.WithRule<IPeriodOrderRule>(new PeriodOrderRule());
            var period = new VdPocoPeriod { From = new DateTime(2026, 2, 1), To = new DateTime(2026, 1, 1) };
            var poco = new VdPoco { Name = null, Min = 5, Max = 1, CheckCode = false };

            Assert.Equal("=From after To/Error", Describe(_context.Engine(typeof(VdPocoPeriod)).GetAllBrokenRules(period)));
            Assert.Equal("Name=Name required/Error; Max=Max > Min/Error; Alias=Alias required/Error; " +
                "Remark=Remark required/Warning", Describe(_context.Engine(typeof(VdPoco)).GetAllBrokenRules(poco)));
        }

        [Fact]
        public void InstanceOfAnotherType_ThrowsArgumentException()
        {
            var engine = _context.Engine(typeof(VdPoco));

            var ex = Assert.Throws<ArgumentException>(() => engine.GetBrokenRules(new VdMaxLength(), nameof(VdPoco.Name)));
            Assert.Throws<ArgumentException>(() => engine.GetAllBrokenRules(new VdMaxLength()));
            Assert.Throws<ArgumentNullException>(() => engine.GetBrokenRules(null));
            Assert.Throws<ArgumentException>(() => engine.GetBrokenRules(new VdPoco(), "Unknown"));

            Assert.Contains("is not assignable to entity type", ex.Message);
        }

        [Fact]
        public void PropertyRuleResultNamingNoProperty_Throws()
        {
            _context.WithRule<IReportingRule>(new ReportingRule { Property = null });

            var ex = Assert.Throws<InvalidOperationException>(
                () => _context.Broken(new VdReporting(), nameof(VdReporting.Name)));

            Assert.Contains($"Property rule {typeof(ReportingRule).FullName} on {typeof(VdReporting).FullName}.Name " +
                "reported a broken rule for no property: a property rule reports to the property it validates", ex.Message);
        }

        [Fact]
        public void PropertyRuleResultNamingAnotherProperty_Throws()
        {
            _context.WithRule<IReportingRule>(new ReportingRule { Property = nameof(VdReporting.Other) });

            var ex = Assert.Throws<InvalidOperationException>(
                () => _context.Broken(new VdReporting(), nameof(VdReporting.Name)));

            Assert.Contains("reported a broken rule for property Other", ex.Message);
        }

        [Fact]
        public void EntityRuleResultNamingAProperty_Throws()
        {
            _context.WithRule<IPeriodOrderRule>(new PeriodOrderRule { Property = nameof(VdPocoPeriod.From) });
            var period = new VdPocoPeriod { From = new DateTime(2026, 2, 1), To = new DateTime(2026, 1, 1) };

            var ex = Assert.Throws<InvalidOperationException>(
                () => _context.Engine(typeof(VdPocoPeriod)).GetBrokenRules(period));

            Assert.Contains("reported a broken rule for property From: an entity rule reports to the entity (no property)",
                ex.Message);
        }

        [Fact]
        public void EnabledProperty_FalseTrueInversed()
        {
            var engine = _context.Engine(typeof(VdPoco));

            Assert.Empty(engine.GetBrokenRules(new VdPoco { CheckCode = false }, nameof(VdPoco.Code)));
            Assert.Single(engine.GetBrokenRules(new VdPoco { CheckCode = true }, nameof(VdPoco.Code)));
            Assert.Single(engine.GetBrokenRules(new VdPoco { CheckCode = false }, nameof(VdPoco.Alias)));
            Assert.Empty(engine.GetBrokenRules(new VdPoco { CheckCode = true }, nameof(VdPoco.Alias)));
        }

        [Fact]
        public void WarningRule_ReportedAsWarning_ObjectStaysValid()
        {
            var range = new VdRange(_context) { Hint = null };
            range.CheckRules();

            Assert.Equal("Hint=Hint required/Warning", Describe(range.BrokenRules.ToCollection()
                .Where(r => r.Severity == RuleSeverity.Warning)));
            Assert.True(range.IsValid);
            Assert.True(range.HasWarnings);
        }

        [Fact]
        public void NullIsValidRule_NullValue_RuleBodyNotCalled()
        {
            var rule = new CountingRule();
            _context.WithRule<ICountingRule>(rule);

            _context.Broken(new VdCounting { Name = null }, nameof(VdCounting.Name));
            _context.Broken(new VdCounting { Name = "x" }, nameof(VdCounting.Name));

            Assert.Equal(1, rule.Calls);
        }

        [Fact]
        public void RuleResolvedToAnIncompatibleImplementation_EngineCreationThrows()
        {
            _context.WithRule<IRequiredRule>(new TestMinLengthRule());

            var ex = Assert.Throws<InvalidOperationException>(() => _context.Engine(typeof(VdPoco)));

            Assert.Contains($"Validation rule resolved for {typeof(IRequiredRule).FullName} is of incompatible type " +
                typeof(TestMinLengthRule).FullName, ex.Message);
        }

        [Fact]
        public void EntityRules_RunOnEntityCall_NotOnPropertyCall()
        {
            var rule = new PeriodOrderRule();
            _context.WithRule<IPeriodOrderRule>(rule);
            var engine = _context.Engine(typeof(VdPocoPeriod));
            var period = new VdPocoPeriod();

            Assert.Empty(engine.GetBrokenRules(period, nameof(VdPocoPeriod.From)));
            Assert.Equal(0, rule.Runs);
            Assert.Empty(engine.GetBrokenRules(period));
            Assert.Equal(1, rule.Runs);
            Assert.True(engine.EntityValidationDependsOn(nameof(VdPocoPeriod.To)));
        }
    }
}
