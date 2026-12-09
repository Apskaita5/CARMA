using System;
using System.ComponentModel;
using System.Linq;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class ListBindingTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void BindingMode_Set_PropagatesToChildren()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            var line = new OrderLine(_context);
            list.Add(line);

            list.BindingMode = BindingMode.Wpf;

            Assert.Equal(BindingMode.Wpf, line.BindingMode);
        }

        [Fact]
        public void NotifyPropertyChangingEnabled_Set_PropagatesToChildren()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            var line = new OrderLine(_context);
            list.Add(line);

            list.NotifyPropertyChangingEnabled = true;

            Assert.True(line.NotifyPropertyChangingEnabled);
        }

        [Fact]
        public void NotifyPropertyChangedEnabled_Set_NotPropagated_ChildrenStayOn()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            var line = new OrderLine(_context);
            list.Add(line);

            list.NotifyPropertyChangedEnabled = false;

            Assert.True(line.NotifyPropertyChangedEnabled);
        }

        [Fact]
        public void BindingOptions_FromParentObject()
        {
            var order = new Order(new DomainTestContext(BindingMode.Wpf));

            order.NotifyPropertyChangingEnabled = true;

            Assert.Equal(BindingMode.Wpf, order.Lines.BindingMode);
            Assert.True(order.Lines.NotifyPropertyChangingEnabled);
        }

        [Fact]
        public void CollectionChanged_WinFormsNever_WpfForEachKind()
        {
            var winForms = new DomainBindingList<OrderLine>(_context);
            var wpf = new DomainBindingList<OrderLine>(new DomainTestContext(BindingMode.Wpf));
            var winFormsEvents = new EventRecorder(winForms);
            var wpfEvents = new EventRecorder(wpf);
            var winFormsState = new ListStateRecorder<OrderLine>(winForms);
            var wpfState = new ListStateRecorder<OrderLine>(wpf);

            foreach (var list in new[] { winForms, wpf })
            {
                list.Add(TestData.StoredLine(_context, "a"));
                list.Add(TestData.StoredLine(_context, "b"));
                list[1] = TestData.StoredLine(_context, "c");
                list.MoveItemUp(list[1]);
                list.RemoveAt(0);
                list.Clear();
            }

            Assert.Empty(winFormsEvents.Of("Collection"));
            Assert.Equal(new[] { "Collection:Add", "Collection:Add", "Collection:Replace", "Collection:Move",
                "Collection:Remove", "Collection:Reset" }, wpfEvents.Of("Collection"));
            // the bookkeeping done at every event of each kind, in both modes
            Assert.Empty(winFormsState.Violations);
            Assert.Empty(wpfState.Violations);
            Assert.Equal(new[] { "List:ItemAdded", "List:ItemAdded", "List:ItemChanged", "Child:Replace",
                "List:ItemMoved", "Removing", "List:ItemDeleted", "Removing", "List:Reset" }, winFormsState.Events);
        }

        [Fact]
        public void ChildChanged_ItemProperty_Raised()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            var line = new OrderLine(_context);
            list.Add(line);
            var events = new EventRecorder(list);

            line.Qty = 4;

            Assert.Equal(new[] { "Child:Qty" }, events.Of("Child"));
        }

        [Fact]
        public void ChildChanged_NestedChild_Forwarded()
        {
            var list = new DomainBindingList<Address>(_context);
            var address = new Address(_context);
            list.Add(address);
            var events = new EventRecorder(list);

            address.Kid.Name = "k";

            Assert.Equal(new[] { "Child:Name" }, events.Of("Child"));
        }

        [Fact]
        public void SuppressListChangedEvents_Nested_RestoresPreviousValue()
        {
            var list = new DomainBindingList<OrderLine>(_context);

            using (list.SuppressListChangedEvents)
            {
                using (list.SuppressListChangedEvents) Assert.False(list.RaiseListChangedEvents);
                Assert.False(list.RaiseListChangedEvents);
            }

            Assert.True(list.RaiseListChangedEvents);
        }

        [Fact]
        public void AddNew_UsesFactory_WithParentObject()
        {
            var order = new Order(_context);
            IDomainObject seenParent = null;
            order.Lines.ChildFactory = new DelegateFactory((parent, context) =>
            {
                seenParent = parent;
                return new OrderLine(context) { Name = "made" };
            });

            var created = order.Lines.AddNew();

            Assert.Equal("made", created.Name);
            Assert.Same(order, seenParent);
            Assert.Same(order.Lines, created.Parent);
        }

        [Fact]
        public void AddNew_NoFactory_ThrowsNotSupported()
        {
            var list = new DomainBindingList<OrderLine>(_context) { ChildFactory = null };

            Assert.Throws<NotSupportedException>(() => list.AddNew());
        }

        [Fact]
        public void CancelNew_RemovesPendingNew_NotDeleted()
        {
            var list = new DomainBindingList<OrderLine>(_context);

            var created = list.AddNew();
            list.CancelNew(list.IndexOf(created));

            Assert.Empty(list);
            Assert.Empty(list.DeletedList);
        }

        [Fact]
        public void GetMetadata_ThrowsNotSupported()
        {
            var list = new DomainBindingList<OrderLine>(_context);

            Assert.Throws<NotSupportedException>(() => list.GetMetadata());
        }

        [Fact]
        public void DerivedList_CreatesOwnChildren_InAddNewAndMerge()
        {
            var list = new OwnLineList(_context);

            var added = list.AddNew();
            list.Merge(new System.Collections.Generic.List<OrderLine> { TestData.NewLine(_context, "in") },
                (target, source) => target.Qty = source.Qty);

            Assert.Equal("created", added.Name);
            Assert.Equal("created", Assert.Single(list).Name);
        }

        [Fact]
        public void DerivedList_IsSavableOverride_Honoured()
        {
            var list = new OwnLineList(_context);
            list.Add(TestData.NewLine(_context));
            var savable = list.IsSavable;

            list.Blocked = true;

            Assert.True(savable);
            Assert.False(list.IsSavable);
        }

        private sealed class DelegateFactory : IChildFactory<OrderLine>
        {
            private readonly Func<IDomainObject, IDomainContext, OrderLine> _create;

            public DelegateFactory(Func<IDomainObject, IDomainContext, OrderLine> create) => _create = create;

            public OrderLine CreateNew(IDomainObject parent, IDomainContext context) => _create(parent, context);
        }
    }
}
