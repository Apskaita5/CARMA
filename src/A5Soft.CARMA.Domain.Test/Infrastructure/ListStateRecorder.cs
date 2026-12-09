using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    /// <summary>
    /// Checks a list's bookkeeping at each event it raises (ListChanged, CollectionChanged, RemovingItem and
    /// ChildChanged), so that a handler (a parent's among them) never sees an operation half done: every child in the
    /// list has the list as its parent and is not deleted; every child in the deleted list has no parent and is
    /// deleted; a child removed (RemovingItem) is out of the list. Optionally takes a snapshot of the parent's state at
    /// each event, and records the events in order.
    /// </summary>
    public sealed class ListStateRecorder<TChild> where TChild : class, ITrackState
    {
        private readonly DomainBindingList<TChild> _list;
        private readonly Func<string> _snapshot;

        public ListStateRecorder(DomainBindingList<TChild> list, Func<string> snapshot = null)
        {
            _list = list ?? throw new ArgumentNullException(nameof(list));
            _snapshot = snapshot;

            list.ListChanged += (s, e) => Check("List:" + e.ListChangedType, null);
            ((INotifyCollectionChanged)list).CollectionChanged += (s, e) => Check("Collection:" + e.Action, null);
            list.RemovingItem += (s, e) => Check("Removing", (TChild)e.RemovingItem);
            list.ChildChanged += (s, e) =>
            {
                // the list's own changes only (a replacement); an item's change leaves the bookkeeping as it is
                if (ReferenceEquals(e.ChildObject, list)) Check("Child:" + e.CollectionChangedArgs?.Action, null);
            };
        }

        /// <summary>
        /// The events checked, in order.
        /// </summary>
        public List<string> Events { get; } = new List<string>();

        /// <summary>
        /// The parent's state at each event (the snapshot function's result), in order.
        /// </summary>
        public List<string> Snapshots { get; } = new List<string>();

        /// <summary>
        /// The bookkeeping found wrong, with the event it was found at.
        /// </summary>
        public List<string> Violations { get; } = new List<string>();

        private void Check(string eventName, TChild removed)
        {
            Events.Add(eventName);
            if (null != _snapshot) Snapshots.Add(_snapshot());

            foreach (var child in _list)
            {
                if (!ReferenceEquals(((IChild)child).Parent, _list))
                    Violations.Add($"{eventName}: {child} in the list has another parent");
                if (child.IsDeleted) Violations.Add($"{eventName}: {child} in the list is deleted");
                if (_list.DeletedList.Contains(child))
                    Violations.Add($"{eventName}: {child} is both in the list and deleted");
                if (child is IBindable bindable && !bindable.NotifyPropertyChangedEnabled)
                    Violations.Add($"{eventName}: {child} in the list has no binding options");
            }

            foreach (var child in _list.DeletedList)
            {
                if (null != ((IChild)child).Parent) Violations.Add($"{eventName}: deleted {child} has a parent");
                if (!child.IsDeleted) Violations.Add($"{eventName}: deleted {child} is not marked deleted");
            }

            if (null != removed && _list.Contains(removed))
                Violations.Add($"{eventName}: removed {removed} is still in the list");
        }
    }
}
