using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    // B102: a list completes an operation (hooks, parent, deleted list) before it raises any event, so that a handler,
    // its parent's among them, sees the list as it is after the operation
    public class ListEventStateTests
    {
        // the parent's state that the list's bookkeeping decides (its total is the parent's own, recalculated when it
        // handles the list's change)
        private static string ParentState(Order order)
            => $"dirty={order.IsDirty} deleted={order.Lines.DeletedList.Count} count={order.Lines.Count}";

        [Theory]
        [InlineData(BindingMode.WinForms)]
        [InlineData(BindingMode.Wpf)]
        public void Remove_BookkeepingDoneBeforeEveryEvent_ParentSeesItDirty(BindingMode mode)
        {
            var context = new DomainTestContext(mode);
            var order = TestData.StoredOrder(context, "o1", "a", "b");
            var line = order.Lines[0];
            var recorder = new ListStateRecorder<OrderLine>(order.Lines, () => ParentState(order));
            var seenByParent = new System.Collections.Generic.List<string>();
            order.ChildChanged += (s, e) => seenByParent.Add(ParentState(order) + $" total={order.Total}");

            order.Lines.Remove(line);

            Assert.Empty(recorder.Violations);
            Assert.Equal(mode == BindingMode.Wpf
                ? new[] { "Removing", "List:ItemDeleted", "Collection:Remove" }
                : new[] { "Removing", "List:ItemDeleted" }, recorder.Events);
            Assert.All(recorder.Snapshots, s => Assert.Equal("dirty=True deleted=1 count=1", s));
            Assert.Equal(new[] { "dirty=True deleted=1 count=1 total=1" }, seenByParent);
            Assert.True(line.IsDeleted);
            Assert.Null(line.Parent);
        }

        [Theory]
        [InlineData(BindingMode.WinForms)]
        [InlineData(BindingMode.Wpf)]
        public void Replace_ParentRecalculatesWithTheNewItem(BindingMode mode)
        {
            var context = new DomainTestContext(mode);
            var order = TestData.StoredOrder(context, "o1", "a", "b");
            var old = order.Lines[0];
            var replacement = TestData.NewLine(context, "n", 50);
            var recorder = new ListStateRecorder<OrderLine>(order.Lines, () => ParentState(order));

            order.Lines[0] = replacement;

            Assert.Empty(recorder.Violations);
            Assert.Equal(51, order.Total);
            Assert.Same(replacement, order.Lines[0]);
            Assert.Same(order.Lines, replacement.Parent);
            Assert.Same(old, Assert.Single(order.Lines.DeletedList));
            Assert.Null(old.Parent);
            Assert.Equal(mode == BindingMode.Wpf
                ? new[] { "List:ItemChanged", "Collection:Replace", "Child:Replace" }
                : new[] { "List:ItemChanged", "Child:Replace" }, recorder.Events);
        }

        [Fact]
        public void Replace_RaisesOneItemChangedAndOneChildChangedReplace_NoReset()
        {
            var context = new DomainTestContext();
            var list = new DomainBindingList<OrderLine>(context);
            var old = TestData.StoredLine(context, "a");
            var replacement = TestData.NewLine(context);
            list.Add(old);
            var events = new EventRecorder(list);

            list[0] = replacement;

            Assert.Equal(new[] { "List:ItemChanged:0" }, events.Of("List"));
            Assert.Equal(new[] { "Child:Replace" }, events.Of("Child"));
            var args = Assert.Single(events.ChildArgs);
            Assert.Same(list, args.ChildObject);
            Assert.Same(replacement, args.CollectionChangedArgs.NewItems[0]);
            Assert.Same(old, args.CollectionChangedArgs.OldItems[0]);
            Assert.Equal(0, args.CollectionChangedArgs.NewStartingIndex);
        }

        [Fact]
        public void Replace_ParentListRulesRechecked_ParentOnChildChangedOnce()
        {
            var context = new DomainTestContext();
            var order = TestData.StoredOrder(context, "o1", "a");
            var before = order.ChildChangedCount;

            order.Lines[0] = TestData.NewLine(context, "n", 7);

            Assert.Equal(before + 1, order.ChildChangedCount);
            Assert.Equal(7, order.Total);
        }

        [Fact]
        public void Replace_InGrandchildList_ForwardedWithItsCollectionArguments()
        {
            var context = new DomainTestContext();
            var orders = new DomainBindingList<Order>(context);
            var order = TestData.StoredOrder(context, "o1", "a");
            orders.Add(order);
            var events = new EventRecorder(orders);

            order.Lines[0] = TestData.NewLine(context);

            var args = events.ChildArgs.Single(a => null != a.CollectionChangedArgs);
            Assert.Same(order.Lines, args.ChildObject);
            Assert.Equal(NotifyCollectionChangedAction.Replace, args.CollectionChangedArgs.Action);
        }

        [Theory]
        [InlineData(BindingMode.WinForms)]
        [InlineData(BindingMode.Wpf)]
        public void Insert_ChildAttachedBeforeEveryEvent(BindingMode mode)
        {
            var context = new DomainTestContext(mode);
            var order = TestData.StoredOrder(context, "o1", "a");
            var line = TestData.NewLine(context, "x", 3);
            var recorder = new ListStateRecorder<OrderLine>(order.Lines, () => ParentState(order));
            var parentSeen = new System.Collections.Generic.List<bool>();
            order.ChildChanged += (s, e) => parentSeen.Add(ReferenceEquals(line.Parent, order.Lines)
                && line.BindingMode == mode && line.NotifyPropertyChangedEnabled);

            order.Lines.Add(line);

            Assert.Empty(recorder.Violations);
            Assert.Equal(mode == BindingMode.Wpf
                ? new[] { "List:ItemAdded", "Collection:Add" }
                : new[] { "List:ItemAdded" }, recorder.Events);
            Assert.Equal(new[] { true }, parentSeen);
            Assert.Equal(4, order.Total);
        }

        [Theory]
        [InlineData(BindingMode.WinForms)]
        [InlineData(BindingMode.Wpf)]
        public void Clear_RemovingItemForEachThenOneReset_AfterTheBookkeeping(BindingMode mode)
        {
            var context = new DomainTestContext(mode);
            var order = TestData.StoredOrder(context, "o1", "a", "b");
            var recorder = new ListStateRecorder<OrderLine>(order.Lines, () => ParentState(order));
            var parentEvents = 0;
            order.ChildChanged += (s, e) => parentEvents++;

            order.Lines.Clear();

            Assert.Empty(recorder.Violations);
            Assert.Equal(mode == BindingMode.Wpf
                ? new[] { "Removing", "Removing", "List:Reset", "Collection:Reset" }
                : new[] { "Removing", "Removing", "List:Reset" }, recorder.Events);
            Assert.All(recorder.Snapshots, s => Assert.Equal("dirty=True deleted=2 count=0", s));
            Assert.Equal(0, order.Total);
            Assert.Equal(1, parentEvents);
        }

        [Fact]
        public void Move_NoBookkeeping_OneItemMoved()
        {
            var context = new DomainTestContext(BindingMode.Wpf);
            var list = new DomainBindingList<OrderLine>(context);
            list.AddRange(new[] { TestData.NewLine(context, "a"), TestData.NewLine(context, "b") });
            var recorder = new ListStateRecorder<OrderLine>(list);

            list.MoveItemDown(list[0]);

            Assert.Empty(recorder.Violations);
            Assert.Equal(new[] { "List:ItemMoved", "Collection:Move" }, recorder.Events);
        }

        [Fact]
        public void AddRange_WithReset_EveryChildAttachedBeforeTheReset()
        {
            var context = new DomainTestContext(BindingMode.Wpf);
            var list = new DomainBindingList<OrderLine>(context);
            var recorder = new ListStateRecorder<OrderLine>(list);

            list.AddRange(new[] { TestData.NewLine(context, "a"), TestData.NewLine(context, "b") },
                raiseResetEvent: true);

            Assert.Empty(recorder.Violations);
            Assert.Equal(new[] { "List:Reset", "Collection:Reset" }, recorder.Events);
        }

        [Fact]
        public void Merge_RemovesAndAdds_BookkeepingDoneBeforeEveryEvent()
        {
            var context = new DomainTestContext();
            var order = TestData.StoredOrder(context, "o1", "a", "b");
            var recorder = new ListStateRecorder<OrderLine>(order.Lines);
            var given = new[] { TestData.StoredLine(context, "b", "b", 2), TestData.NewLine(context, "n", 3) };

            order.Lines.Merge(given, (target, source) => { target.Name = source.Name; target.Qty = source.Qty; });

            Assert.Empty(recorder.Violations);
            Assert.Equal(new[] { "b", "n" }, order.Lines.Select(l => l.Name).ToArray());
            Assert.Equal(5, order.Total);
        }

        [Theory]
        [InlineData(BindingMode.WinForms)]
        [InlineData(BindingMode.Wpf)]
        public void AddNewThenCancelNew_BookkeepingDoneBeforeEveryEvent_CancelledEntityNotKept(BindingMode mode)
        {
            var context = new DomainTestContext(mode);
            var order = TestData.StoredOrder(context, "o1", "a");
            var recorder = new ListStateRecorder<OrderLine>(order.Lines, () => ParentState(order));

            var line = order.Lines.AddNew();
            var added = order.Lines.Count;
            ((System.ComponentModel.ICancelAddNew)order.Lines).CancelNew(order.Lines.IndexOf(line));

            Assert.Empty(recorder.Violations);
            Assert.Equal(2, added);
            Assert.Single(order.Lines);
            Assert.Empty(order.Lines.DeletedList);
            Assert.Null(line.Parent);
            Assert.Equal("List:ItemAdded", recorder.Events[0]);
            Assert.Contains("List:ItemDeleted", recorder.Events);
        }

        [Fact]
        public void AddNewThenEndNew_Committed_RemovedLaterIsDeleted()
        {
            var context = new DomainTestContext();
            var order = TestData.StoredOrder(context, "o1", "a");
            var line = order.Lines.AddNew();
            order.Lines.EndNew(order.Lines.IndexOf(line));
            ((System.ComponentModel.ICancelAddNew)order.Lines).CancelNew(order.Lines.IndexOf(line));
            var keptAfterCancel = order.Lines.Contains(line);
            var stored = order.Lines[0];

            order.Lines.Remove(stored);

            Assert.True(keptAfterCancel);
            Assert.Same(stored, Assert.Single(order.Lines.DeletedList));
        }

        [Fact]
        public void RemovedChild_DeletionRaisesNothingOnTheList()
        {
            // the child's own deletion (MarkDeleted raises a whole object change) no longer reaches the list,
            // which would raise a reset for it
            var context = new DomainTestContext();
            var list = new DomainBindingList<OrderLine>(context);
            list.Add(TestData.StoredLine(context, "a"));
            var events = new EventRecorder(list);

            list.RemoveAt(0);

            Assert.DoesNotContain(events.Of("List"), e => e.StartsWith("List:Reset"));
            Assert.Empty(events.Of("Child"));
        }
    }
}
