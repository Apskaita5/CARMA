namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// A bare BindableBase exposing its protected members and counting its change hooks.
    /// </summary>
    public sealed class Bindable : BindableBase
    {
        public int BindingModeChanges { get; private set; }

        public int NotifyChangedChanges { get; private set; }

        public int NotifyChangingChanges { get; private set; }

        public void Raise(params string[] names) => OnPropertiesChanged(names);

        public void RaiseOne(string name) => OnPropertyChanged(name);

        public void RaiseChanging(params string[] names) => OnPropertiesChanging(names);

        protected override void OnBindingModeChanged() => BindingModeChanges++;

        protected override void OnNotifyPropertyChangedEnabledChanged() => NotifyChangedChanges++;

        protected override void OnNotifyPropertyChangingEnabledChanged() => NotifyChangingChanges++;
    }
}
