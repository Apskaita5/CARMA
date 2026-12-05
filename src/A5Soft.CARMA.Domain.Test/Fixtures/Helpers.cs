using System;
using System.ComponentModel;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// A disposable value for <c>SetObjectPropertyValue(disposeOld: true)</c>.
    /// </summary>
    public sealed class Disposable : IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose() => IsDisposed = true;
    }

    /// <summary>
    /// A child that notifies but has no state (a non-stateful child field).
    /// </summary>
    public sealed class NotifyingThing : INotifyPropertyChanged
    {
        private string _value;

        public string Value
        {
            get => _value;
            set
            {
                _value = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    /// <summary>
    /// An incoming child for a merge of a list of non-entity children.
    /// </summary>
    public sealed class KidRef : IDomainEntity<AddressKid>
    {
        public DomainEntityIdentity<AddressKid> Id { get; set; }

        public bool IsNew { get; set; } = true;
    }
}
