using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class BindableBaseTests
    {
        [Fact]
        public void NotifyPropertyChangedEnabled_Default_IsFalse()
        {
            var bindable = new Bindable();
            var events = new EventRecorder(bindable);

            bindable.RaiseOne("A");

            Assert.False(bindable.NotifyPropertyChangedEnabled);
            Assert.Empty(events.All);
        }

        [Fact]
        public void NotifyPropertyChangingEnabled_Default_IsFalse()
        {
            var bindable = new Bindable { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(bindable);

            bindable.RaiseChanging("A");

            Assert.False(bindable.NotifyPropertyChangingEnabled);
            Assert.Empty(events.Of("Changing"));
        }

        [Fact]
        public void OnPropertyChanged_Enabled_RaisesName()
        {
            var bindable = new Bindable { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(bindable);

            bindable.RaiseOne("A");

            Assert.Equal(new[] { "Changed:A" }, events.All);
        }

        [Fact]
        public void OnPropertiesChanged_WinForms_RaisesFirstNameOnly()
        {
            var bindable = new Bindable { NotifyPropertyChangedEnabled = true, BindingMode = BindingMode.WinForms };
            var events = new EventRecorder(bindable);

            bindable.Raise("A", "B", "C");

            Assert.Equal(new[] { "Changed:A" }, events.All);
        }

        [Fact]
        public void OnPropertiesChanged_Wpf_RaisesEveryNameInOrder()
        {
            var bindable = new Bindable { NotifyPropertyChangedEnabled = true, BindingMode = BindingMode.Wpf };
            var events = new EventRecorder(bindable);

            bindable.Raise("A", "B", "C");

            Assert.Equal(new[] { "Changed:A", "Changed:B", "Changed:C" }, events.All);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void OnPropertiesChanged_NoNames_RaisesWholeObject(bool nullArray)
        {
            var bindable = new Bindable { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(bindable);

            if (nullArray) bindable.Raise(null);
            else bindable.Raise();

            Assert.Equal(new[] { "Changed:" }, events.All);
        }

        [Fact]
        public void OnPropertiesChanging_NoNames_RaisesWholeObject()
        {
            var bindable = new Bindable { NotifyPropertyChangingEnabled = true };
            var events = new EventRecorder(bindable);

            bindable.RaiseChanging();

            Assert.Equal(new[] { "Changing:" }, events.All);
        }

        [Fact]
        public void OnPropertiesChanging_Disabled_RaisesNothing()
        {
            var bindable = new Bindable { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(bindable);

            bindable.RaiseChanging("A", "B");
            bindable.RaiseChanging();

            Assert.Empty(events.All);
        }

        [Fact]
        public void SuspendBindings_InBlock_RaisesNothing()
        {
            var bindable = new Bindable { NotifyPropertyChangedEnabled = true, NotifyPropertyChangingEnabled = true };
            var events = new EventRecorder(bindable);

            using (bindable.SuspendBindings())
            {
                bindable.RaiseChanging("A");
                bindable.RaiseOne("A");
            }

            Assert.Empty(events.All);
        }

        [Fact]
        public void SuspendBindings_Nested_ResumesAfterOutermost()
        {
            var bindable = new Bindable { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(bindable);

            using (bindable.SuspendBindings())
            {
                using (bindable.SuspendBindings()) bindable.RaiseOne("A");
                bindable.RaiseOne("B");
            }
            bindable.RaiseOne("C");

            Assert.Equal(new[] { "Changed:C" }, events.All);
        }

        [Fact]
        public void SuspendBindings_DisposeTwice_CountsOnce()
        {
            var bindable = new Bindable { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(bindable);

            var outer = bindable.SuspendBindings();
            var inner = bindable.SuspendBindings();
            inner.Dispose();
            inner.Dispose();
            bindable.RaiseOne("A");
            outer.Dispose();
            bindable.RaiseOne("B");

            Assert.Equal(new[] { "Changed:B" }, events.All);
        }

        [Fact]
        public void SuspendBindings_End_RaisesNothing()
        {
            // documented: the caller refreshes a GUI after a suspended block
            var bindable = new Bindable { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(bindable);

            var suspension = bindable.SuspendBindings();
            bindable.RaiseOne("A");
            suspension.Dispose();

            Assert.Empty(events.All);
        }

        [Fact]
        public void BindingMode_Set_CallsHookOncePerChange()
        {
            var bindable = new Bindable();

            bindable.BindingMode = BindingMode.Wpf;
            bindable.BindingMode = BindingMode.Wpf;
            bindable.BindingMode = BindingMode.WinForms;

            Assert.Equal(2, bindable.BindingModeChanges);
        }

        [Fact]
        public void NotifyFlags_Set_CallHooksOncePerChange()
        {
            var bindable = new Bindable();

            bindable.NotifyPropertyChangedEnabled = true;
            bindable.NotifyPropertyChangedEnabled = true;
            bindable.NotifyPropertyChangingEnabled = true;
            bindable.NotifyPropertyChangingEnabled = false;

            Assert.Equal(1, bindable.NotifyChangedChanges);
            Assert.Equal(2, bindable.NotifyChangingChanges);
        }
    }
}
