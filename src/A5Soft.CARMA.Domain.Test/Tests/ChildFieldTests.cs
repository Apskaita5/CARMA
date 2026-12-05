using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class ChildFieldTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void RegisterCurrentChildValues_SetsParentAndHooks()
        {
            var order = new Order(_context);

            order.Address.Street = "Main";

            Assert.Same(order, order.Address.Parent);
            Assert.Same(order, order.Lines.Parent);
            Assert.Equal(1, order.ChildChangedCount);
        }

        [Fact]
        public void RegisterCurrentChildValues_OneChildInTwoFields_Throws()
        {
            var line = new OrderLine(_context);

            Assert.Throws<InvalidOperationException>(() => new TwoFieldsShared(_context, line));
        }

        [Fact]
        public void SetChildPropertyValue_Replace_DetachesOldHooksNew()
        {
            var order = new Order(_context);
            var old = order.Address;
            var replacement = new Address(_context);

            order.Address = replacement;
            var countAfterReplace = order.ChildChangedCount;
            old.Street = "old";
            var afterOldChange = order.ChildChangedCount;
            replacement.Street = "new";

            Assert.True(order.LastResult);
            Assert.Null(old.Parent);
            Assert.Same(order, replacement.Parent);
            Assert.Equal(countAfterReplace, afterOldChange);
            Assert.Equal(countAfterReplace + 1, order.ChildChangedCount);
        }

        [Fact]
        public void SetChildPropertyValue_SameInstance_NoChange()
        {
            var order = new Order(_context);

            order.Address = order.Address;

            Assert.False(order.LastResult);
        }

        [Fact]
        public void SetChildPropertyValue_ChildOfOtherObject_Throws_NothingChanged()
        {
            var first = new Order(_context);
            var second = new Order(_context);
            var own = second.Address;

            Assert.Throws<InvalidOperationException>(() => second.Address = first.Address);
            Assert.Same(own, second.Address);
            Assert.Same(first, first.Address.Parent);
        }

        [Fact]
        public void SetChildPropertyValue_DeletedChild_Throws()
        {
            var order = new Order(_context);
            var line = TestData.StoredLine(_context, "l1");
            order.Lines.Add(line);
            order.Lines.Remove(line);
            var holder = new TwoFields(_context);

            Assert.True(line.IsDeleted);
            Assert.Throws<InvalidOperationException>(() => holder.A = line);
            Assert.Null(holder.A);
        }

        [Fact]
        public void SetChildPropertyValue_HeldByOtherField_Throws_ClearFirstThenMove()
        {
            var holder = new TwoFields(_context);
            var line = new OrderLine(_context);
            holder.A = line;

            Assert.Throws<InvalidOperationException>(() => holder.B = line);
            holder.A = null;
            holder.B = line;

            Assert.Same(line, holder.B);
            Assert.Same(holder, line.Parent);
        }

        [Fact]
        public void SetChildPropertyValue_WrongField_Throws()
        {
            var order = new Order(_context);

            var ex = Assert.Throws<InvalidOperationException>(() => order.SetAddressThroughSpare(new Address(_context)));

            Assert.Contains(nameof(Order.Address), ex.Message);
        }

        [Fact]
        public void SetChildPropertyValue_Locked_ReturnsFalse()
        {
            var locked = new Locked(_context);
            var line = new OrderLine(_context);

            locked.Kid = line;

            Assert.False(locked.LastResult);
            Assert.Null(locked.Kid);
            Assert.Null(line.Parent);
        }

        [Fact]
        public void SetChildField_NotDirty_Hooked()
        {
            var order = TestData.StoredOrder(_context);
            var address = new Address(_context);

            order.SetAddressField(address);
            address.Street = "x";

            Assert.False(order.IsSelfDirty);
            Assert.Same(order, address.Parent);
            Assert.Equal(1, order.ChildChangedCount);
        }

        [Fact]
        public void ChildChanged_FieldChildPropertyChange_RaisedOnce()
        {
            var order = new Order(_context);
            var events = new EventRecorder(order);

            order.Address.Street = "x";

            Assert.Equal(new[] { "Child:Street" }, events.Of("Child"));
        }

        [Fact]
        public void ChildChanged_ListItemChange_RaisedOnce()
        {
            var order = new Order(_context);
            var line = new OrderLine(_context);
            order.Lines.Add(line);
            var events = new EventRecorder(order);

            line.Name = "x";

            Assert.Equal(new[] { "Child:Name" }, events.Of("Child"));
        }

        [Fact]
        public void ChildChanged_GrandchildChange_BubblesOnce()
        {
            var order = new Order(_context);
            var events = new EventRecorder(order);

            order.Address.Kid.Name = "k";

            Assert.Equal(new[] { "Child:Name" }, events.Of("Child"));
        }

        [Fact]
        public void ChildChanged_ListAddRemoveReplace_Raised()
        {
            var order = new Order(_context);
            var events = new EventRecorder(order);

            order.Lines.Add(new OrderLine(_context));
            var afterAdd = events.Count("Child");
            order.Lines[0] = new OrderLine(_context);
            var afterReplace = events.Count("Child");
            order.Lines.RemoveAt(0);

            Assert.True(afterAdd > 0);
            Assert.True(afterReplace > afterAdd);
            Assert.True(events.Count("Child") > afterReplace);
        }

        [Fact]
        public void OnChildChanged_Override_RecalculatesCachedTotal()
        {
            var order = new Order(_context) { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(order);
            var line = new OrderLine(_context) { Qty = 3 };

            order.Lines.Add(line);
            var afterAdd = order.Total;
            line.Qty = 5;

            Assert.Equal(3, afterAdd);
            Assert.Equal(5, order.Total);
            Assert.Equal(2, events.Of("Changed").Count(e => e == "Changed:Total"));
        }

        [Fact]
        public void BindingMode_Change_PropagatesThreeLevels()
        {
            var order = new Order(_context);
            var line = new OrderLine(_context);
            order.Lines.Add(line);

            order.BindingMode = BindingMode.Wpf;

            Assert.Equal(BindingMode.Wpf, order.Lines.BindingMode);
            Assert.Equal(BindingMode.Wpf, line.BindingMode);
            Assert.Equal(BindingMode.Wpf, order.Address.BindingMode);
            Assert.Equal(BindingMode.Wpf, order.Address.Kid.BindingMode);
        }

        [Fact]
        public void NotifyPropertyChangingEnabled_Change_PropagatesToChildren()
        {
            var order = new Order(_context);
            var line = new OrderLine(_context);
            order.Lines.Add(line);

            order.NotifyPropertyChangingEnabled = true;

            Assert.True(order.Address.NotifyPropertyChangingEnabled);
            Assert.True(order.Address.Kid.NotifyPropertyChangingEnabled);
            Assert.True(line.NotifyPropertyChangingEnabled);
        }

        [Fact]
        public void Child_NotifyPropertyChangedEnabled_TurnedOnByParent()
        {
            var order = new Order(_context);

            Assert.False(order.NotifyPropertyChangedEnabled);
            Assert.True(order.Address.NotifyPropertyChangedEnabled);
            Assert.True(order.Address.Kid.NotifyPropertyChangedEnabled);
        }

        [Fact]
        public void NonStatefulChild_Bubbles_WithoutState()
        {
            var order = TestData.StoredOrder(_context);
            var events = new EventRecorder(order);

            order.Tag.Value = "x";

            Assert.Equal(new[] { "Child:Value" }, events.Of("Child"));
            Assert.False(order.IsDirty);
        }

        [Fact]
        public void ChildFieldDeclaredByInterface_NotTracked()
        {
            // documented: a child field is declared by the child's type, or no state cascades
            var holder = new InterfaceHolder(_context);
            holder.Clean();
            var list = (DomainBindingList<OrderLine>)holder.Lines;

            list.Add(new OrderLine(_context));

            Assert.True(list.IsDirty);
            Assert.False(holder.IsDirty);
        }

        [Fact]
        public void DuplicateChildFieldForProperty_ThrowsOnCreate()
        {
            Assert.Throws<InvalidOperationException>(() => new DuplicateChildField(_context));
        }

        [Fact]
        public void ValueTypeChildField_ThrowsOnCreate()
        {
            Assert.Throws<InvalidOperationException>(() => new ValueTypeChildField(_context));
        }

        [Fact]
        public void MissingRegisterCurrentChildValues_NoBubbling_StateStillCascades()
        {
            // why the ChildFields convention requires the call (A2)
            var holder = new NoRegister(_context);
            holder.Clean();
            var events = new EventRecorder(holder);

            holder.Lines.Add(new OrderLine(_context));

            Assert.Empty(events.Of("Child"));
            Assert.True(holder.IsDirty);
        }

        [Fact]
        public void GetBrokenRulesTree_IncludesFieldChildWarnings()
        {
            var holder = new TwoFields(_context);
            var line = new OrderLine(_context) { Name = "n", Qty = 1 };
            holder.A = line;
            line.CheckRules();

            var tree = holder.GetBrokenRulesTree();

            Assert.True(holder.IsValid);
            Assert.Equal(1, tree.Count(RuleSeverity.Warning));
            Assert.Equal(0, tree.Count(RuleSeverity.Error));
        }

        [Fact]
        public void CollectionChild_Bubbles_WithCollectionArgs_NoState()
        {
            var holder = new TagsHolder(_context);
            holder.Clean();
            var events = new EventRecorder(holder);

            holder.Tags.Add("a");

            // an ObservableCollection also raises PropertyChanged (Count, Item[]): each is passed on
            var collectionArgs = Assert.Single(events.ChildArgs.Where(a => null != a.CollectionChangedArgs));
            Assert.Equal(NotifyCollectionChangedAction.Add, collectionArgs.CollectionChangedArgs.Action);
            Assert.Equal(new[] { "Child:Add", "Child:Count", "Child:Item[]" }, events.Of("Child").OrderBy(e => e, StringComparer.Ordinal).ToArray());
            Assert.False(holder.IsDirty);
        }

        [Fact]
        public void CollectionChild_Replaced_OldUnhooked()
        {
            var holder = new TagsHolder(_context);
            var old = holder.Tags;
            var replacement = new ObservableCollection<string>();
            holder.Tags = replacement;
            var events = new EventRecorder(holder);

            old.Add("old");
            var afterOld = events.Count("Child");
            replacement.Add("new");

            Assert.Equal(0, afterOld);
            Assert.True(events.Count("Child") > 0);
        }
    }
}
