using System;
using System.Linq;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Validation
{
    public class EntityRulesTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();
        private readonly PeriodOrderRule _rule = new PeriodOrderRule();
        private readonly AnyChangeRule _anyChange = new AnyChangeRule();

        public EntityRulesTests()
        {
            _context.WithRule<IPeriodOrderRule>(_rule).WithRule<IAnyChangeRule>(_anyChange);
        }

        private static string EntityErrors<T>(T entity) where T : DomainObject<T>
            => string.Join("; ", entity.BrokenRules.ToCollection().Where(r => r.Property.Length < 1)
                .Select(r => r.Description));

        [Fact]
        public void NoRelatedProperties_AnyPropertySet_RuleRerunsAndErrorFollows()
        {
            var period = new VdAnyPeriod(_context);

            period.From = new DateTime(2027, 1, 1);
            Assert.Equal("From after To", EntityErrors(period));
            Assert.False(period.IsValid);

            period.Note = "changed";
            Assert.Equal(2, _rule.Runs);

            period.To = new DateTime(2027, 12, 31);
            Assert.Equal(string.Empty, EntityErrors(period));
            Assert.True(period.IsValid);
        }

        [Fact]
        public void RelatedPropertiesA_OtherPropertySet_NotRerun()
        {
            var period = new VdRelatedPeriod(_context);

            period.To = new DateTime(2025, 1, 1);
            period.Note = "changed";

            Assert.Equal(0, _rule.Runs);
            Assert.Equal(string.Empty, EntityErrors(period));
        }

        [Fact]
        public void RelatedPropertiesA_ASet_Rerun()
        {
            var period = new VdRelatedPeriod(_context);

            period.From = new DateTime(2027, 1, 1);

            Assert.Equal(1, _rule.Runs);
            Assert.Equal("From after To", EntityErrors(period));
        }

        [Fact]
        public void EnabledPropertyChanged_Rerun()
        {
            var period = new VdEnabledPeriod(_context) { Check = false };

            period.From = new DateTime(2027, 1, 1);   // disabled: the rule body does not run, nothing reported
            Assert.Equal(0, _rule.Runs);
            Assert.Equal(string.Empty, EntityErrors(period));

            period.Check = true;                      // the enabled property counts as related
            Assert.Equal(1, _rule.Runs);
            Assert.Equal("From after To", EntityErrors(period));
        }

        [Fact]
        public void PropertyCheck_NeverRemovesAnEntityResult()
        {
            var period = new VdRelatedPeriod(_context);
            period.From = new DateTime(2027, 1, 1);

            period.Note = null;           // a property re-check of another property
            period.Changed(nameof(VdRelatedPeriod.Note));

            Assert.Equal("From after To", EntityErrors(period));
            Assert.Equal(1, period.BrokenRules.WarningCount);
        }

        [Fact]
        public void TwoEntityRules_OneWithoutRelatedProperties_DependsOnEveryProperty()
        {
            var period = new VdMixedPeriod(_context);
            var engine = _context.Engine(typeof(VdMixedPeriod));

            period.Note = "changed";

            Assert.True(engine.EntityValidationDependsOn(nameof(VdMixedPeriod.Note)));
            Assert.True(engine.EntityValidationDependsOn("Secret"));
            Assert.Equal(1, _rule.Runs);       // both rules run when any rule depends on any property
            Assert.Equal(1, _anyChange.Runs);
            Assert.False(_context.Engine(typeof(VdRelatedPeriod)).EntityValidationDependsOn(nameof(VdRelatedPeriod.Note)));
        }

        [Fact]
        public void PropertyWithoutMetadataSet_RulesWithoutRelatedPropertiesRerun()
        {
            var anyPeriod = new VdAnyPeriod(_context);
            var relatedPeriod = new VdRelatedPeriod(_context);

            anyPeriod.SetSecret("s");
            Assert.Equal(1, _rule.Runs);

            relatedPeriod.SetSecret("s");
            Assert.Equal(1, _rule.Runs);
        }

        [Fact]
        public void EntityRuleNamingAnUnknownRelatedProperty_EngineCreationThrows()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => _context.Engine(typeof(VdBadRelatedPeriod)));

            Assert.Contains("[PeriodOrder] names related property Unknown, which is not a property of the type with metadata",
                ex.Message);
        }

        [Fact]
        public void SuspendValidation_NoRerunInside_CheckRulesAfterRuns()
        {
            var period = new VdAnyPeriod(_context);

            using (period.SuspendValidation())
            {
                period.From = new DateTime(2027, 1, 1);
                Assert.Equal(0, _rule.Runs);
            }
            Assert.Equal(string.Empty, EntityErrors(period));

            period.CheckRules();

            Assert.Equal(1, _rule.Runs);
            Assert.Equal("From after To", EntityErrors(period));
        }

        [Fact]
        public void CheckRules_EntityAndPropertyResultsReplacedAsAWhole()
        {
            var period = new VdAnyPeriod(_context);
            using (period.SuspendValidation())
            {
                period.From = new DateTime(2027, 1, 1);
                period.Note = null;
            }
            period.CheckRules();
            Assert.Equal(1, period.BrokenRules.ErrorCount);
            Assert.Equal(1, period.BrokenRules.WarningCount);

            using (period.SuspendValidation())
            {
                period.From = new DateTime(2026, 1, 1);
                period.Note = "note";
            }
            period.CheckRules();

            Assert.Empty(period.BrokenRules.ToCollection());
        }
    }
}
