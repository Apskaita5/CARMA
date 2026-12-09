using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class ListBasicsTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void Constructor_Context_RootList()
        {
            var list = new DomainBindingList<OrderLine>(new DomainTestContext(BindingMode.Wpf));

            Assert.True(list.AllowNew);
            Assert.Equal(BindingMode.Wpf, list.BindingMode);
            Assert.Null(list.Parent);
            Assert.False(list.IsChild);
            Assert.NotNull(list.ChildFactory);
        }

        [Fact]
        public void Constructor_Parent_UnknownProperty_Throws()
        {
            var order = new Order(_context);

            Assert.Throws<ArgumentException>(() => new DomainBindingList<OrderLine>(order, "NoSuchProperty", _context));
        }

        [Fact]
        public void Constructor_Parent_SetsParentAndName()
        {
            var order = new Order(_context);

            var list = new DomainBindingList<OrderLine>(order, nameof(Order.Lines), _context);

            Assert.Same(order, list.Parent);
            Assert.True(list.IsChild);
            Assert.Equal("Lines", list.GetBrokenRulesTree().EntityDisplayName);
        }

        [Fact]
        public void CopyConstructor_CopiesChildrenAndSettings_BindingModeFirst()
        {
            var source = new DomainBindingList<OrderLine>(new DomainTestContext(BindingMode.Wpf));
            source.Add(TestData.NewLine(_context, "a"));
            source.Add(TestData.NewLine(_context, "b"));
            source.AllowRemove = false;

            var copy = new DomainBindingList<OrderLine>(source, null, l => new OrderLine(l));

            Assert.Equal(new[] { "a", "b" }, copy.Select(l => l.Name).ToArray());
            Assert.False(copy.AllowRemove);
            Assert.Equal(BindingMode.Wpf, copy.BindingMode);
            Assert.All(copy, l => Assert.Equal(BindingMode.Wpf, l.BindingMode));
            Assert.All(copy, l => Assert.Same(copy, l.Parent));
        }

        [Fact]
        public void CopyConstructor_RootListToParent_Throws_ToNullAllowed()
        {
            var root = new DomainBindingList<OrderLine>(_context);
            var order = new Order(_context);

            Assert.Throws<ArgumentException>(() => new DomainBindingList<OrderLine>(root, order, l => new OrderLine(l)));
            var rootCopy = new DomainBindingList<OrderLine>(root, null, l => new OrderLine(l));
            Assert.False(rootCopy.IsChild);
        }

        [Fact]
        public void CopyConstructor_NewParentWithoutProperty_Throws()
        {
            var order = new Order(_context);
            var settings = new Settings(_context);

            Assert.Throws<ArgumentException>(() => new DomainBindingList<OrderLine>(order.Lines, settings, l => new OrderLine(l)));
        }

        [Fact]
        public void Add_SetsParent_HooksEvents_AppliesBindingOptions()
        {
            var list = new DomainBindingList<OrderLine>(new DomainTestContext(BindingMode.Wpf));
            var line = new OrderLine(_context);
            var events = new EventRecorder(list);

            list.Add(line);
            events.Clear();
            line.Name = "x";

            Assert.Same(list, line.Parent);
            Assert.Equal(BindingMode.Wpf, line.BindingMode);
            Assert.True(line.NotifyPropertyChangedEnabled);
            Assert.Equal(new[] { "Child:Name" }, events.Of("Child"));
        }

        [Fact]
        public void Add_Null_Throws()
        {
            var list = new DomainBindingList<OrderLine>(_context);

            Assert.Throws<ArgumentNullException>(() => list.Add(null));
        }

        [Fact]
        public void Add_ChildOfOtherParentOrAlreadyHere_Throws()
        {
            var first = new DomainBindingList<OrderLine>(_context);
            var second = new DomainBindingList<OrderLine>(_context);
            var line = new OrderLine(_context);
            first.Add(line);

            Assert.Throws<InvalidOperationException>(() => second.Add(line));
            Assert.Throws<InvalidOperationException>(() => first.Add(line));
            Assert.Single(first);
            Assert.Empty(second);
        }

        [Fact]
        public void Remove_Stored_ToDeletedList_MarkedDeleted_Detached()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            var line = TestData.StoredLine(_context, "l1");
            list.Add(line);

            list.Remove(line);

            Assert.Empty(list);
            Assert.Same(line, Assert.Single(list.DeletedList));
            Assert.True(line.IsDeleted);
            Assert.Null(line.Parent);
        }

        [Fact]
        public void Remove_New_NotKept_ListNotDirty()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            var line = new OrderLine(_context);
            list.Add(line);

            list.Remove(line);

            Assert.Empty(list.DeletedList);
            Assert.False(list.IsDirty);
        }

        [Theory]
        [InlineData(BindingMode.WinForms)]
        [InlineData(BindingMode.Wpf)]
        public void Remove_RaisesRemovingItemAfterRemoval(BindingMode mode)
        {
            var list = new DomainBindingList<OrderLine>(new DomainTestContext(mode));
            var line = TestData.StoredLine(_context, "l1");
            list.Add(line);
            var stillInList = true;
            list.RemovingItem += (s, e) => stillInList = list.Contains((OrderLine)e.RemovingItem);
            var events = new EventRecorder(list);
            var state = new ListStateRecorder<OrderLine>(list);

            list.Remove(line);

            Assert.False(stillInList);
            Assert.Equal(1, events.Count("Removing"));
            Assert.Contains("List:ItemDeleted:0", events.All);
            Assert.Equal(mode == BindingMode.Wpf ? 1 : 0, events.Count("Collection"));
            // the removal complete at each event: RemovingItem first, then ListChanged and CollectionChanged
            Assert.Empty(state.Violations);
            Assert.Equal("Removing", state.Events[0]);
        }

        [Fact]
        public void Clear_AllowRemoveFalse_Throws_OtherwiseDeletesAllAndResets()
        {
            var locked = new DomainBindingList<OrderLine>(_context);
            locked.Add(TestData.StoredLine(_context, "l1"));
            locked.AllowRemove = false;
            var list = new DomainBindingList<OrderLine>(_context);
            list.Add(TestData.StoredLine(_context, "a"));
            list.Add(TestData.StoredLine(_context, "b"));
            var events = new EventRecorder(list);
            var state = new ListStateRecorder<OrderLine>(list);

            Assert.Throws<InvalidOperationException>(() => locked.Clear());
            list.Clear();

            Assert.Single(locked);
            Assert.Empty(list);
            Assert.Equal(2, list.DeletedList.Count);
            // one reset (none for each child's deletion), after the bookkeeping
            Assert.Equal(new[] { "List:Reset:-1" }, events.Of("List"));
            Assert.Empty(state.Violations);
        }

        [Fact]
        public void Indexer_Replace_DeletesOld_NoRemovingItem_RaisesReplace()
        {
            var list = new DomainBindingList<OrderLine>(new DomainTestContext(BindingMode.Wpf));
            var old = TestData.StoredLine(_context, "l1");
            list.Add(old);
            var events = new EventRecorder(list);
            var state = new ListStateRecorder<OrderLine>(list);

            list[0] = new OrderLine(_context);

            Assert.Same(old, Assert.Single(list.DeletedList));
            Assert.Equal(0, events.Count("Removing"));
            Assert.Contains("Collection:Replace", events.All);
            Assert.Empty(state.Violations);
            Assert.Equal(new[] { "List:ItemChanged", "Collection:Replace", "Child:Replace" }, state.Events);
        }

        [Fact]
        public void Indexer_Replace_AllowRemoveFalse_Throws()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            var old = new OrderLine(_context);
            list.Add(old);
            list.AllowRemove = false;

            Assert.Throws<InvalidOperationException>(() => list[0] = new OrderLine(_context));
            Assert.Same(old, list[0]);
        }

        [Fact]
        public void MoveItemUpDown_SwapsRaisesMoved_EdgesNoOp_ForeignThrows()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            var a = TestData.NewLine(_context, "a");
            var b = TestData.NewLine(_context, "b");
            var c = TestData.NewLine(_context, "c");
            list.AddRange(new[] { a, b, c });
            var events = new EventRecorder(list);
            var state = new ListStateRecorder<OrderLine>(list);

            list.MoveItemDown(a);
            list.MoveItemUp(c);
            var order = list.Select(l => l.Name).ToArray();
            list.MoveItemUp(list[0]);
            list.MoveItemDown(list[2]);

            Assert.Equal(new[] { "b", "c", "a" }, order);
            Assert.Equal(new[] { "b", "c", "a" }, list.Select(l => l.Name).ToArray());
            Assert.Equal(2, events.Of("List").Count(e => e.StartsWith("List:ItemMoved")));
            Assert.Empty(state.Violations);
            Assert.Throws<InvalidOperationException>(() => list.MoveItemUp(new OrderLine(_context)));
        }

        [Fact]
        public void AddRange_ResetOrItemAddedEvents_EmptyRaisesNothing()
        {
            var withReset = new DomainBindingList<OrderLine>(_context);
            var withoutReset = new DomainBindingList<OrderLine>(_context);
            var empty = new DomainBindingList<OrderLine>(_context);
            var resetEvents = new EventRecorder(withReset);
            var addedEvents = new EventRecorder(withoutReset);
            var emptyEvents = new EventRecorder(empty);
            var resetState = new ListStateRecorder<OrderLine>(withReset);
            var addedState = new ListStateRecorder<OrderLine>(withoutReset);

            withReset.AddRange(new[] { new OrderLine(_context), new OrderLine(_context) }, raiseResetEvent: true);
            withoutReset.AddRange(new[] { new OrderLine(_context), new OrderLine(_context) });
            empty.AddRange(new OrderLine[0], raiseResetEvent: true);

            Assert.Equal(new[] { "List:Reset:-1" }, resetEvents.Of("List"));
            Assert.Equal(new[] { "List:ItemAdded:0", "List:ItemAdded:1" }, addedEvents.Of("List"));
            Assert.Empty(emptyEvents.All);
            // each child attached before its ItemAdded, every child before the reset
            Assert.Empty(resetState.Violations);
            Assert.Empty(addedState.Violations);
        }

        [Fact]
        public void AddRange_Reset_RefusedItem_ResetStillRaised()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            list.Add(TestData.StoredLine(_context, "x1"));
            var events = new EventRecorder(list);
            var range = new[] { TestData.StoredLine(_context, "x2"), TestData.StoredLine(_context, "x3"),
                TestData.StoredLine(_context, "x1") };

            Assert.Throws<InvalidOperationException>(() => list.AddRange(range, raiseResetEvent: true));

            Assert.Equal(3, list.Count);
            Assert.Equal(new[] { "List:Reset:-1" }, events.Of("List"));
            Assert.True(list.RaiseListChangedEvents);
        }
    }
}
