using System.Linq;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    // B103: in WPF binding mode a domain object announces IsDirty, IsValid, IsSavable and HasWarnings when they change
    public class StateNotificationTests
    {
        private static readonly string[] StateNames =
            { "Changed:IsDirty", "Changed:IsValid", "Changed:IsSavable", "Changed:HasWarnings" };

        private static Order BoundOrder(BindingMode mode, out EventRecorder events, params string[] lineIds)
        {
            var order = TestData.StoredOrder(new DomainTestContext(mode), "o1", lineIds);
            order.NotifyPropertyChangedEnabled = true;
            events = new EventRecorder(order);
            return order;
        }

        private static string[] States(EventRecorder events)
            => events.Of("Changed").Where(e => StateNames.Contains(e)).ToArray();

        [Fact]
        public void Wpf_PropertyChange_AnnouncesTheStateThatChanged_OnlyOnce()
        {
            var order = BoundOrder(BindingMode.Wpf, out var events);

            order.Name = "changed";
            var first = events.All;
            events.Clear();
            order.Name = "changed again";

            Assert.Equal(new[] { "Changed:Name", "Changed:IsDirty", "Changed:IsSavable" }, first);
            Assert.Equal(new[] { "Changed:Name" }, events.All);
        }

        [Fact]
        public void WinForms_PropertyChange_NoStateNames()
        {
            var order = BoundOrder(BindingMode.WinForms, out var events);

            order.Name = "changed";

            Assert.Equal(new[] { "Changed:Name" }, events.All);
        }

        [Fact]
        public void Wpf_ChildChange_AnnouncesTheParentState()
        {
            var order = BoundOrder(BindingMode.Wpf, out var events, "a");
            order.Clean();      // the bindings read the state: the state announced is known
            events.Clear();
            var before = order.ChildChangedCount;

            order.Lines[0].Name = "";
            var invalid = States(events);
            var invalidRuns = order.ChildChangedCount - before;
            events.Clear();
            before = order.ChildChangedCount;
            order.Lines[0].Name = "fixed";
            var valid = States(events);
            var validRuns = order.ChildChangedCount - before;
            events.Clear();
            order.Lines[0].Qty = 2;

            Assert.Equal(new[] { "Changed:IsDirty", "Changed:IsValid" }, invalid);
            Assert.Equal(new[] { "Changed:IsValid", "Changed:IsSavable" }, valid);
            Assert.Empty(States(events));
            Assert.Contains("Changed:Total", events.All);
            // B108: one edit is one child change for the parent, whatever state the child announces
            Assert.Equal(1, invalidRuns);
            Assert.Equal(1, validRuns);
        }

        [Fact]
        public void Wpf_ChildStateAnnouncements_NotChildChanges()
        {
            var order = BoundOrder(BindingMode.Wpf, out var events, "a");
            var listEvents = new EventRecorder(order.Lines);
            var before = order.ChildChangedCount;

            order.Lines[0].Name = "";

            Assert.Equal(new[] { "Child:Name" }, events.Of("Child"));
            Assert.Equal(new[] { "Child:Name" }, listEvents.Of("Child"));
            Assert.Equal(1, order.ChildChangedCount - before);
            // the list's own ItemChanged still refreshes a grid bound to the item's state
            Assert.Equal(3, listEvents.Of("List").Count);
        }

        [Fact]
        public void Wpf_FieldChildChange_ParentOnChildChangedOnce()
        {
            var context = new DomainTestContext(BindingMode.Wpf);
            var order = TestData.StoredOrder(context);
            order.Address = new Address.Dto { Id = "a1", Street = "old" }.ToEntity(context);
            order.NotifyPropertyChangedEnabled = true;
            var events = new EventRecorder(order);
            order.Clean();      // the bindings read the state: the state announced is known
            events.Clear();
            var before = order.ChildChangedCount;

            order.Address.Street = "new";

            Assert.Equal(new[] { "Child:Street" }, events.Of("Child"));
            Assert.Equal(1, order.ChildChangedCount - before);
        }

        [Fact]
        public void Wpf_ChildChange_StateNeverAnnounced_AnnouncesAllOfIt()
        {
            // the child has changed before the parent learns of it: the state before is unknown
            var order = BoundOrder(BindingMode.Wpf, out var events, "a");

            order.Lines[0].Qty = 2;

            Assert.Equal(StateNames, States(events));
        }

        [Fact]
        public void Wpf_ListRemoval_AnnouncesDirtyAndSavable()
        {
            var order = BoundOrder(BindingMode.Wpf, out var events, "a", "b");
            order.Clean();
            events.Clear();

            order.Lines.RemoveAt(0);

            Assert.Equal(new[] { "Changed:IsDirty", "Changed:IsSavable" }, States(events));
        }

        [Fact]
        public void Wpf_SuspendedBindings_AnnouncedWithTheNextChange()
        {
            var order = BoundOrder(BindingMode.Wpf, out var events);
            order.Clean();
            events.Clear();

            using (order.SuspendBindings()) order.Name = "changed";
            var suspended = events.All;
            order.Amount = 1m;

            Assert.Empty(suspended);
            Assert.Equal(new[] { "Changed:Amount", "Changed:IsDirty", "Changed:IsSavable" }, events.All);
        }

        [Fact]
        public void Wpf_NotificationsOff_NothingRaised()
        {
            var order = BoundOrder(BindingMode.Wpf, out var events);
            order.NotifyPropertyChangedEnabled = false;

            order.Name = "changed";

            Assert.Empty(events.All);
        }

        [Fact]
        public void Wpf_RuleCheck_AnnouncesValidity()
        {
            var line = new OrderLine(new DomainTestContext(BindingMode.Wpf)) { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(line);

            line.Name = "x";
            events.Clear();
            line.Name = "";

            Assert.Equal(new[] { "Changed:IsValid", "Changed:IsSavable" }, States(events));
        }

        [Fact]
        public void Wpf_LockedProperty_NoStateNames()
        {
            var locked = new Locked(new DomainTestContext(BindingMode.Wpf)) { NotifyPropertyChangedEnabled = true };
            locked.Clean();
            var events = new EventRecorder(locked);

            locked.Note = "refused";

            Assert.Equal(new[] { "Changed:Note" }, events.All);
        }

        [Fact]
        public void Wpf_PostProcessingSetter_AnnouncesOnceForTheWholeChange()
        {
            var order = BoundOrder(BindingMode.Wpf, out var events);
            order.Clean();
            events.Clear();

            order.ApplyName("changed", () => order.ChangedMany(nameof(Order.Name), nameof(Order.Amount)));

            Assert.Equal(new[] { "Changed:IsDirty", "Changed:IsSavable" }, States(events));
        }

        [Fact]
        public void Wpf_StatePropertyThrows_LaterChangesStillAnnounced()
        {
            var target = new Throwing(new DomainTestContext(BindingMode.Wpf)) { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(target);
            target.Clean();
            target.Throw = true;

            Assert.Throws<System.InvalidOperationException>(() => target.Name = "a");
            target.Throw = false;
            target.Clean();
            events.Clear();
            target.Name = "b";

            Assert.Equal(new[] { "Changed:Name", "Changed:IsDirty", "Changed:IsSavable" }, events.All);
        }

        private sealed class Throwing : DomainObject<Throwing>
        {
            private string _name;

            public Throwing(IDomainContext context) : base(context) { }

            [System.ComponentModel.Browsable(false)]
            [A5Soft.CARMA.Domain.Metadata.DataAnnotations.IgnorePropertyMetadata]
            public bool Throw { get; set; }

            public string Name { get => _name; set => SetPropertyValue(ref _name, value); }

            public override bool IsSavable
                => Throw ? throw new System.InvalidOperationException("state") : base.IsSavable;

            public void Clean() => MarkClean();
        }

        [Fact]
        public void Wpf_BindingModeChange_ForgetsTheStateAnnounced()
        {
            var order = BoundOrder(BindingMode.Wpf, out var events);
            order.Clean();
            order.BindingMode = BindingMode.WinForms;
            order.Name = "changed";             // not announced in WinForms mode
            order.BindingMode = BindingMode.Wpf;
            events.Clear();

            order.Amount = 1m;

            // the state before the change, captured anew: dirty already
            Assert.Equal(new[] { "Changed:Amount" }, events.All);
        }
    }
}
