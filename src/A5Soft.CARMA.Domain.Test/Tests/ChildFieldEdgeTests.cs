using System;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    // the less common paths of the child fields: a child list replaced, a child that takes no binding options, a
    // property without a child field
    public class ChildFieldEdgeTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void ChildList_Replaced_OldUnhookedAndDetached_NewHooked()
        {
            var holder = new ListHolder(_context);
            var old = holder.Items;
            var replacement = new DomainBindingList<OrderLine>(_context);

            holder.Items = replacement;
            var events = new EventRecorder(holder);
            old.Add(TestData.NewLine(_context));
            var afterOld = events.Count("Child");
            replacement.Add(TestData.NewLine(_context));

            Assert.Equal(0, afterOld);
            Assert.True(events.Count("Child") > 0);
            Assert.Null(old.Parent);
            Assert.Same(holder, replacement.Parent);
            Assert.True(holder.IsDirty);
        }

        [Fact]
        public void ChildList_Replaced_ItsStateCascades_TheOldOneNot()
        {
            var holder = new ListHolder(_context);
            var old = holder.Items;
            holder.Items = new DomainBindingList<OrderLine>(_context);
            holder.Clean();

            old.Add(Invalid());
            var oldCounts = holder.IsDirty || !holder.IsValid;
            holder.Items.Add(Invalid());

            Assert.False(oldCounts);
            Assert.True(holder.IsDirty);
            Assert.False(holder.IsValid);
        }

        // a new line whose required name was cleared: invalid
        private OrderLine Invalid()
        {
            var line = TestData.NewLine(_context);
            line.Name = "";
            return line;
        }

        [Fact]
        public void BindingOptions_Changed_BindableChildrenUpdated_OthersLeftAlone()
        {
            var order = new Order(_context);

            order.BindingMode = BindingMode.Wpf;
            order.NotifyPropertyChangingEnabled = true;

            Assert.Equal(BindingMode.Wpf, order.Address.BindingMode);
            Assert.True(order.Address.NotifyPropertyChangingEnabled);
            Assert.Equal(BindingMode.Wpf, order.Lines.BindingMode);
            Assert.NotNull(order.Tag);
        }

        [Fact]
        public void SetChildField_PropertyWithoutChildField_Throws_NamingIt()
        {
            var holder = new ListHolder(_context);

            var thrown = Assert.Throws<InvalidOperationException>(() => holder.SetByNameWithoutChildField());

            Assert.Contains($"has no child field for property {nameof(ListHolder.Name)}", thrown.Message);
        }

        [Fact]
        public void SetChildField_NoPropertyName_Throws()
        {
            var holder = new ListHolder(_context);

            Assert.Throws<ArgumentNullException>(() => holder.SetWithoutName());
        }

        private sealed class ListHolder : DomainObject<ListHolder>
        {
            private string _name;
            [ChildField(nameof(Items))]
            private DomainBindingList<OrderLine> _items;

            public ListHolder(IDomainContext context) : base(context)
            {
                _items = new DomainBindingList<OrderLine>(this, nameof(Items), context);
                RegisterCurrentChildValues();
            }

            public string Name { get => _name; set => SetPropertyValue(ref _name, value); }

            public DomainBindingList<OrderLine> Items
            {
                get => _items;
                set => SetChildPropertyValue(ref _items, value);
            }

            public void Clean() => MarkClean();

            public void SetByNameWithoutChildField()
                => SetChildField(nameof(Name), ref _items, new DomainBindingList<OrderLine>(Context));

            public void SetWithoutName() => SetChildField(" ", ref _items, null);

            private IDomainContext Context => new DomainTestContext();
        }
    }
}
