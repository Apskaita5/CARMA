using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class BrokenRulesTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private static BrokenRulesCollection Sample() => new BrokenRulesCollection(new[]
        {
            new BrokenRule("R1", "Name", "name missing", RuleSeverity.Error),
            new BrokenRule("R2", "Name", "name short", RuleSeverity.Warning),
            new BrokenRule("R3", "Qty", "qty odd", RuleSeverity.Information),
            new BrokenRule("R4", "Qty", "qty negative", RuleSeverity.Error)
        });

        [Fact]
        public void BrokenRulesCollection_CountsBySeverity()
        {
            var rules = Sample();

            Assert.Equal(2, rules.ErrorCount);
            Assert.Equal(1, rules.WarningCount);
            Assert.Equal(1, rules.InformationCount);
        }

        [Fact]
        public void BrokenRule_Trims_DescriptionRequired()
        {
            var rule = new BrokenRule(" R ", " Name ", " text ", RuleSeverity.Warning);

            Assert.Equal("R", rule.RuleName);
            Assert.Equal("Name", rule.Property);
            Assert.Equal("text", rule.Description);
            Assert.Equal("text", rule.ToString());
            Assert.Throws<ArgumentNullException>(() => new BrokenRule("R", "Name", " ", RuleSeverity.Error));
        }

        [Fact]
        public void GetFirstBrokenRule_ByPropertyAndSeverity()
        {
            var rules = Sample();

            Assert.Equal("name missing", rules.GetFirstBrokenRule("Name").Description);
            Assert.Equal("name short", rules.GetFirstBrokenRule(" Name ", RuleSeverity.Warning).Description);
            Assert.Null(rules.GetFirstBrokenRule("Qty", RuleSeverity.Warning));
        }

        [Fact]
        public void ToString_Overloads_FilterAndSeparator()
        {
            var rules = Sample();

            Assert.Equal("name missing | name short | qty odd | qty negative", rules.ToString(" | "));
            Assert.Equal("name missing;qty negative", rules.ToString(";", RuleSeverity.Error));
            Assert.Equal("qty negative", rules.ToString(";", RuleSeverity.Error, "Qty"));
            Assert.Equal("name short", rules.ToString(RuleSeverity.Warning));
        }

        [Fact]
        public void ToArray_AllOrBySeverity()
        {
            var rules = Sample();

            Assert.Equal(4, rules.ToArray().Length);
            Assert.Equal(new[] { "qty odd" }, rules.ToArray(RuleSeverity.Information));
        }

        [Fact]
        public void Replace_ValidatesBeforeMutation()
        {
            var rules = new EditableRules(new BrokenRule("R1", "A", "kept", RuleSeverity.Error));

            Assert.ThrowsAny<ArgumentException>(() => rules.ReplaceFor("A", new BrokenRule[] { null }));
            rules.ReplaceFor("A", new[] { new BrokenRule("R2", "A", "new", RuleSeverity.Warning) });

            Assert.Equal(0, rules.ErrorCount);
            Assert.Equal("new", rules.ToString());
        }

        [Fact]
        public void Tree_Count_Recursive()
        {
            var root = new BrokenRulesTreeNode("Root", Sample().ToCollection());
            var child = new BrokenRulesTreeNode("Child", new[] { new BrokenRule("R", "X", "child error", RuleSeverity.Error) });
            var grandchild = new BrokenRulesTreeNode("Grand", new[] { new BrokenRule("R", "X", "deep warning", RuleSeverity.Warning) });
            child.AddBrokenRulesForChild(grandchild);
            root.AddBrokenRulesForChild(child);

            Assert.Equal(3, root.Count(RuleSeverity.Error));
            Assert.Equal(2, root.Count(RuleSeverity.Warning));
            Assert.Equal(1, root.Count(RuleSeverity.Information));
        }

        [Fact]
        public void Tree_ToString_PathsAndHeaders_NamelessNodesNoHeader()
        {
            var root = new BrokenRulesTreeNode("Order", new[] { new BrokenRule("R", "A", "root error", RuleSeverity.Error) });
            var list = new BrokenRulesTreeNode("Lines", new BrokenRule[0]);
            var line = new BrokenRulesTreeNode("Line 1", new[] { new BrokenRule("R", "B", "line error", RuleSeverity.Error) });
            var nameless = new BrokenRulesTreeNode(null, new[] { new BrokenRule("R", "C", "nameless error", RuleSeverity.Error) });
            list.AddBrokenRulesForChild(line);
            root.AddBrokenRulesForChild(list);
            root.AddBrokenRulesForChild(nameless);

            var text = root.ToString(RuleSeverity.Error, " | ", " / ");

            Assert.Equal("root error | Lines / Line 1: | line error | nameless error", text);
        }

        [Fact]
        public void Tree_AddSelfOrNull_Throws()
        {
            var node = new BrokenRulesTreeNode("N", new BrokenRule[0]);

            Assert.Throws<ArgumentException>(() => node.AddBrokenRulesForChild(node));
            Assert.Throws<ArgumentNullException>(() => node.AddBrokenRulesForChild(null));
        }

        [Fact]
        public void Tree_ValidChildWithWarning_Included()
        {
            var order = new Order(_context);
            order.Lines.Add(new OrderLine(_context) { Name = "n", Qty = 1 });
            order.CheckRules();

            var tree = order.GetBrokenRulesTree();

            Assert.True(order.IsValid);
            Assert.Equal(1, tree.Count(RuleSeverity.Warning));
            Assert.Contains("Note required", tree.ToString(RuleSeverity.Warning));
        }

        [Fact]
        public void Tree_CleanChildren_NothingReported()
        {
            var order = new Order(_context);
            order.Lines.Add(TestData.NewLine(_context));
            order.CheckRules();

            var tree = order.GetBrokenRulesTree();

            Assert.Equal(0, tree.Count(RuleSeverity.Error) + tree.Count(RuleSeverity.Warning) + tree.Count(RuleSeverity.Information));
            Assert.Equal(string.Empty, tree.ToString(RuleSeverity.Warning));
        }

        [Fact]
        public void Tree_InvalidChild_ErrorsIncluded()
        {
            var order = new Order(_context);
            order.Lines.Add(new OrderLine(_context) { Note = "n", Qty = 1 });
            order.CheckRules();

            var tree = order.GetBrokenRulesTree();

            Assert.Equal(1, tree.Count(RuleSeverity.Error));
            Assert.Contains("Name required", tree.ToString());
            Assert.StartsWith("Lines", tree.ToString());
        }

        private sealed class EditableRules : BrokenRules
        {
            public EditableRules(params BrokenRule[] rules) => AddRange(rules);

            public void ReplaceFor(string property, IEnumerable<BrokenRule> rules) => Replace(r => r.Property == property, rules);
        }
    }
}
