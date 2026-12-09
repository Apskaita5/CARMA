using System;
using System.ComponentModel;
using System.Linq;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class DomainObjectStateTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void New_IsDirtyAndSelfDirty_NoNewData()
        {
            var order = new Order(_context);

            Assert.True(order.IsDirty);
            Assert.True(order.IsSelfDirty);
            Assert.False(order.ContainsNewData);
        }

        [Fact]
        public void MarkClean_ClearsDirtyAndNewData_RaisesWholeObject()
        {
            var order = new Order(_context) { Name = "a" };
            order.NotifyPropertyChangedEnabled = true;
            var events = new EventRecorder(order);

            order.Clean();

            Assert.False(order.IsSelfDirty);
            Assert.False(order.SelfContainsNewData);
            Assert.Equal(new[] { "Changed:" }, events.All);
        }

        [Fact]
        public void MarkDirty_SetsDirtyAndNewData_QuietVariantRaisesNothing()
        {
            var order = TestData.StoredOrder(_context);
            order.NotifyPropertyChangedEnabled = true;
            var events = new EventRecorder(order);

            order.DirtyQuietly();
            var quietEvents = events.All.Count;
            order.Clean();
            events.Clear();
            order.Dirty();

            Assert.True(order.IsDirty);
            Assert.True(order.ContainsNewData);
            Assert.Equal(0, quietEvents);
            Assert.Equal(new[] { "Changed:" }, events.All);
        }

        [Fact]
        public void MarkNew_ClearsDeletedAndNewData_KeepsDirty()
        {
            var order = TestData.StoredOrder(_context);
            order.Name = "changed";
            order.Del();

            order.New();

            Assert.False(order.IsDeleted);
            Assert.False(order.ContainsNewData);
            Assert.True(order.IsDirty);
        }

        [Fact]
        public void MarkDeleted_SetsDeletedAndDirty()
        {
            var order = TestData.StoredOrder(_context);

            order.Del();

            Assert.True(order.IsDeleted);
            Assert.True(order.IsDirty);
        }

        [Fact]
        public void IsDirty_ChildDirty_ParentDirtyNotSelfDirty()
        {
            var order = TestData.StoredOrder(_context, "o1", "l1");

            order.Lines[0].Name = "changed";

            Assert.True(order.IsDirty);
            Assert.False(order.IsSelfDirty);
        }

        [Fact]
        public void ContainsNewData_ChildHasNewData_ParentTrue()
        {
            var order = TestData.StoredOrder(_context, "o1", "l1");

            order.Lines[0].Name = "changed";

            Assert.True(order.ContainsNewData);
            Assert.False(order.SelfContainsNewData);
        }

        [Fact]
        public void IsValid_ChildInvalid_ParentInvalidSelfValid()
        {
            var order = TestData.StoredOrder(_context, "o1", "l1");

            order.Lines[0].Name = "";

            Assert.False(order.IsValid);
            Assert.True(order.IsSelfValid);
        }

        [Fact]
        public void HasWarnings_ChildWarning_ParentTrueNotSelf()
        {
            var order = TestData.StoredOrder(_context, "o1", "l1");

            order.Lines[0].Note = "";

            Assert.True(order.HasWarnings);
            Assert.False(order.HasSelfWarnings);
            Assert.True(order.IsValid);
        }

        [Fact]
        public void IsSavable_DirtyAndValid_OnlyThen()
        {
            var order = TestData.StoredOrder(_context, "o1", "l1");
            var clean = order.IsSavable;

            order.Name = "changed";
            var dirtyValid = order.IsSavable;
            order.Lines[0].Name = "";
            var dirtyInvalid = order.IsSavable;

            Assert.False(clean);
            Assert.True(dirtyValid);
            Assert.False(dirtyInvalid);
        }

        [Fact]
        public void IsSavable_DeletedInvalidIdLessObject_True()
        {
            // a deletion stores no data to validate
            var criteria = new Criteria(_context) { From = new DateTime(2026, 5, 1), To = new DateTime(2026, 4, 1) };
            Assert.False(criteria.IsValid);

            criteria.Del();

            Assert.True(criteria.IsSavable);
        }

        [Fact]
        public void Delete_Root_MarksDeleted()
        {
            var order = TestData.StoredOrder(_context);

            order.Delete();

            Assert.True(order.IsDeleted);
        }

        [Fact]
        public void Delete_Child_ThrowsNotSupported()
        {
            var order = new Order(_context);
            order.Lines.Add(TestData.StoredLine(_context, "l1"));

            Assert.Throws<NotSupportedException>(() => order.Lines[0].Delete());
            Assert.Throws<NotSupportedException>(() => order.Address.Delete());
        }

        [Fact]
        public void Delete_DetachedFormerChild_Allowed()
        {
            var order = new Order(_context);
            var address = order.Address;
            order.Address = null;

            address.Delete();

            Assert.True(address.IsDeleted);
        }

        [Fact]
        public void IsChild_FollowsParent()
        {
            var order = new Order(_context);
            var address = order.Address;
            var held = address.IsChild;

            order.Address = null;

            Assert.True(held);
            Assert.False(address.IsChild);
            Assert.Null(address.Parent);
        }

        [Fact]
        public void CheckRules_Cascades_UnlessTurnedOff()
        {
            var order = new Order(_context);
            order.Lines.Add(new OrderLine(_context));
            Assert.True(order.IsValid); // rules not checked yet

            order.CheckRules(false);
            var withoutChildren = order.IsValid;
            order.CheckRules();

            Assert.True(withoutChildren);
            Assert.False(order.IsValid);
        }

        [Theory]
        [InlineData(BindingMode.WinForms, new[] { "Changed:" })]
        [InlineData(BindingMode.Wpf, new[] { "Changed:Name", "Changed:Qty", "Changed:Note", "Changed:IsValid",
            "Changed:IsSavable", "Changed:HasWarnings" })]
        public void CheckRules_RaisesByBindingMode(BindingMode mode, string[] expected)
        {
            var line = new OrderLine(new DomainTestContext(mode)) { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(line);

            line.CheckRules();

            Assert.Equal(expected, events.Of("Changed").Where(e => e != "Changed:Id").ToArray());
        }

        [Fact]
        public void SuspendValidation_ChangedProperty_NoRulesChecked_StillNotifies()
        {
            var line = TestData.StoredLine(_context, "l1");
            line.NotifyPropertyChangedEnabled = true;
            var events = new EventRecorder(line);

            using (line.SuspendValidation()) line.Name = "";

            Assert.True(line.IsValid);
            Assert.Equal(new[] { "Changed:Name" }, events.All);
        }

        [Fact]
        public void SuspendValidation_NestedAndDoubleDispose_ResumesAfterOutermost()
        {
            var line = TestData.StoredLine(_context, "l1");

            var outer = line.SuspendValidation();
            var inner = line.SuspendValidation();
            inner.Dispose();
            inner.Dispose();
            line.Name = "";
            var stillSuspended = line.IsValid;
            outer.Dispose();
            line.Name = "a";
            line.Name = "";

            Assert.True(stillSuspended);
            Assert.False(line.IsValid);
        }

        [Fact]
        public void SuspendValidation_End_DoesNotRevalidate()
        {
            var line = TestData.StoredLine(_context, "l1");

            using (line.SuspendValidation()) line.Name = "";
            var afterBlock = line.IsValid;
            line.CheckRules();

            Assert.True(afterBlock);
            Assert.False(line.IsValid);
        }

        [Fact]
        public void CanWriteProperty_LockedFalse_UnlockedTrue_NamesTrimmed()
        {
            var locked = new Locked(_context);

            Assert.False(locked.CanWriteProperty(nameof(Locked.Status)));
            Assert.False(locked.CanWriteProperty(" Status "));
            Assert.True(locked.CanWriteProperty(nameof(Locked.Name)));
        }

        [Fact]
        public void IDataErrorInfo_Error_ListsErrorsOnly()
        {
            var line = new OrderLine(_context) { Qty = 1 };
            line.CheckRules();
            var info = (IDataErrorInfo)line;

            Assert.Contains("Name required", info.Error);
            Assert.DoesNotContain("Note", info.Error);
        }

        [Fact]
        public void IDataErrorInfo_Indexer_FirstErrorOfColumn()
        {
            var line = new OrderLine(_context) { Qty = 1 };
            line.CheckRules();
            var info = (IDataErrorInfo)line;

            Assert.Equal("Name required", info[nameof(OrderLine.Name)]);
            Assert.Equal(string.Empty, info[nameof(OrderLine.Note)]);
            Assert.Equal(string.Empty, info["Unknown"]);
        }

        [Fact]
        public void IDataErrorInfo_ValidObject_Empty()
        {
            var line = TestData.NewLine(_context);
            line.CheckRules();
            var info = (IDataErrorInfo)line;

            Assert.True(line.IsSelfValid);
            Assert.Equal(string.Empty, info.Error);
            Assert.Equal(string.Empty, info[nameof(OrderLine.Name)]);
            Assert.Equal(string.Empty, info[null]);
        }

        [Fact]
        public void IDataErrorInfo_WarningOnly_Empty()
        {
            var line = TestData.NewLine(_context, note: "");
            line.CheckRules();
            var info = (IDataErrorInfo)line;

            Assert.True(line.HasSelfWarnings);
            Assert.Equal(string.Empty, info.Error);
            Assert.Equal(string.Empty, info[nameof(OrderLine.Note)]);
        }

        // B111: LockedProperties read on every check; null is no locked properties
        [Fact]
        public void LockedProperties_Null_NothingLocked()
        {
            var target = new NullLocked(_context);

            target.Name = "x";

            Assert.Equal("x", target.Name);
            Assert.True(target.CanWriteProperty(nameof(NullLocked.Name)));
        }

        [Fact]
        public void LockedProperties_ChangingWithState_ReadOnEveryCheck()
        {
            var target = new NullLocked(_context);
            target.Name = "a";
            target.Lock = true;
            target.Name = "b";
            var locked = target.Name;
            target.Lock = false;
            target.Name = "c";

            Assert.Equal("a", locked);
            Assert.Equal("c", target.Name);
        }

        private sealed class NullLocked : DomainObject<NullLocked>
        {
            private string _name;

            public NullLocked(IDomainContext context) : base(context) { }

            [System.ComponentModel.Browsable(false)]
            [A5Soft.CARMA.Domain.Metadata.DataAnnotations.IgnorePropertyMetadata]
            public bool Lock { get; set; }

            public string Name { get => _name; set => SetPropertyValue(ref _name, value); }

            public override string[] LockedProperties => Lock ? new[] { nameof(Name) } : null;
        }

        [Fact]
        public void Equals_IsReference_GetHashCode_IsInstance()
        {
            var first = new OrderLine(_context);
            var second = new OrderLine(_context);

            Assert.False(first.Equals(second));
            Assert.True(first.Equals(first));
            Assert.Equal(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(first), first.GetHashCode());
        }
    }
}
