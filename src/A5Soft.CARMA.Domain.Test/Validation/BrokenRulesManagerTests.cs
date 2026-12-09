using System;
using System.Linq;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Validation
{
    // the broken rules manager is internal: its behaviour is observed through the domain object that owns it
    public class BrokenRulesManagerTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private static string Of(BrokenRules rules, string property)
            => string.Join("; ", rules.ToCollection().Where(r => r.Property == property).Select(r => r.Description));

        [Fact]
        public void PropertyChange_AnnouncesThePropertyAndItsDependents()
        {
            var range = new VdRange(new DomainTestContext(BindingMode.Wpf)) { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(range);

            range.Min = 20;

            Assert.Contains("Changed:Min", events.All);
            Assert.Contains("Changed:Max", events.All);
            Assert.DoesNotContain("Changed:Name", events.All);
        }

        [Fact]
        public void PropertyWithoutMetadata_OnlyAnnounced_NoRulesRun()
        {
            _context.WithRule<IPeriodOrderRule>(new PeriodOrderRule());
            var period = new VdRelatedPeriod(_context) { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(period);

            period.SetSecret("s");

            Assert.Equal(new[] { "Changed:Secret" }, events.Of("Changed"));
            Assert.Empty(period.BrokenRules.ToCollection());
        }

        [Fact]
        public void BlankPropertyName_ThrowsArgumentNullException()
        {
            var range = new VdRange(_context);

            Assert.Throws<ArgumentNullException>(() => range.Changed(" "));
        }

        [Fact]
        public void Counts_BySeverity()
        {
            var range = new VdRange(_context) { Name = null, Hint = null, Info = null, Min = 20 };

            Assert.Equal(2, range.BrokenRules.ErrorCount);
            Assert.Equal(1, range.BrokenRules.WarningCount);
            Assert.Equal(1, range.BrokenRules.InformationCount);
        }

        [Fact]
        public void Recheck_ReplacesOnlyThePropertysResults()
        {
            var range = new VdRange(_context) { Name = null, Hint = null };

            range.Name = "named";

            Assert.Equal(string.Empty, Of(range.BrokenRules, nameof(VdRange.Name)));
            Assert.Equal("Hint required", Of(range.BrokenRules, nameof(VdRange.Hint)));
        }

        [Fact]
        public void DependentProperty_ResultRefreshedThroughTheReferenceProperty()
        {
            var range = new VdRange(_context);

            range.Min = 20;
            Assert.Equal("Max > Min", Of(range.BrokenRules, nameof(VdRange.Max)));

            range.Min = 1;
            Assert.Equal(string.Empty, Of(range.BrokenRules, nameof(VdRange.Max)));
        }

        [Fact]
        public void CopyConstructor_NewManagerSameEngineNoResults()
        {
            var source = new VdRange(_context) { Name = null };

            var copy = new VdRange(source);

            Assert.Equal(1, source.BrokenRules.ErrorCount);
            Assert.Empty(copy.BrokenRules.ToCollection());
            Assert.Same(source.GetMetadata(), copy.GetMetadata());
            copy.CheckRules();
            Assert.Equal("Name required", Of(copy.BrokenRules, nameof(VdRange.Name)));
            Assert.Equal(1, source.BrokenRules.ErrorCount);
        }

        [Fact]
        public void ToCollectionAndTree_SnapshotsNotLive()
        {
            var range = new VdRange(_context) { Name = null };
            var collection = range.BrokenRules.ToCollection();
            var tree = range.GetBrokenRulesTree();

            range.Name = "named";

            Assert.Single(collection);
            Assert.Equal(1, tree.Count(RuleSeverity.Error));
            Assert.Empty(range.BrokenRules.ToCollection());
        }

        [Fact]
        public void ChildListItemAddedOrRemoved_ListPropertyRechecked()
        {
            var basket = new VdBasket(_context);
            basket.CheckRules();
            Assert.Equal("ItemCount.TooFew:Lines:1", Of(basket.BrokenRules, nameof(VdBasket.Lines)));

            basket.Lines.Add(TestData.NewLine(_context));
            Assert.Equal(string.Empty, Of(basket.BrokenRules, nameof(VdBasket.Lines)));

            basket.Lines.Add(TestData.NewLine(_context));
            basket.Lines.Add(TestData.NewLine(_context));
            Assert.Equal("ItemCount.TooMany:Lines:2", Of(basket.BrokenRules, nameof(VdBasket.Lines)));

            basket.Lines.RemoveAt(0);
            Assert.Equal(string.Empty, Of(basket.BrokenRules, nameof(VdBasket.Lines)));
        }

        [Fact]
        public void ItemPropertyChange_ListPropertyNotRechecked()
        {
            var rule = new CountingItemCountRule();
            _context.WithRule<IItemCountRule>(rule);
            var basket = new VdBasket(_context);

            basket.Lines.Add(TestData.NewLine(_context));
            Assert.Equal(1, rule.Runs);

            basket.Lines[0].Name = "renamed";
            basket.Lines[0].Qty = 5;

            Assert.Equal(1, rule.Runs);
        }

        [Fact]
        public void ChildBecomesInvalid_ParentIsValidFalse()
        {
            var basket = new VdBasket(_context);
            basket.Lines.Add(TestData.NewLine(_context));
            basket.CheckRules();
            Assert.True(basket.IsValid);

            basket.Lines[0].Name = null;

            Assert.True(basket.IsSelfValid);
            Assert.False(basket.IsValid);
        }

        [Fact]
        public void BrokenRulesCollection_Constructors_SetPropertyAndSeverity()
        {
            var single = new BrokenRulesCollection("text", "Name", RuleSeverity.Warning);
            var entity = new BrokenRulesCollection("entity text");
            var listed = new BrokenRulesCollection(new[] { new BrokenRule("R", "A", "a", RuleSeverity.Error), null });

            Assert.Equal("Name", single.ToCollection().Single().Property);
            Assert.Equal(1, single.WarningCount);
            Assert.Equal(string.Empty, entity.ToCollection().Single().Property);
            Assert.Equal(1, entity.ErrorCount);
            Assert.Single(listed.ToCollection());
            Assert.Empty(new BrokenRulesCollection((System.Collections.Generic.IEnumerable<BrokenRule>)null).ToCollection());
            Assert.Throws<ArgumentNullException>(() => new BrokenRulesCollection(" "));
            Assert.Throws<ArgumentNullException>(() => new BrokenRulesCollection((BrokenRule)null));
        }
    }
}
