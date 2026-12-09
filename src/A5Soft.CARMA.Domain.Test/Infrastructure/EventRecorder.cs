using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    /// <summary>
    /// Records the events an object raises, in order: "Changed:Name", "Changing:Name", "Child:Name",
    /// "List:ItemAdded:0", "Collection:Add", "Removing". An empty property name stands for the whole object.
    /// </summary>
    public sealed class EventRecorder
    {
        private readonly List<string> _events = new List<string>();

        public EventRecorder(object source)
        {
            if (null == source) throw new ArgumentNullException(nameof(source));

            if (source is INotifyPropertyChanged changed)
                changed.PropertyChanged += (s, e) => _events.Add("Changed:" + (e.PropertyName ?? string.Empty));
            if (source is INotifyPropertyChanging changing)
                changing.PropertyChanging += (s, e) => _events.Add("Changing:" + (e.PropertyName ?? string.Empty));
            if (source is INotifyChildChanged child)
                child.ChildChanged += (s, e) =>
                {
                    ChildArgs.Add(e);
                    _events.Add("Child:" + Describe(e));
                };
            if (source is IBindingList list)
                list.ListChanged += (s, e) =>
                _events.Add("List:" + e.ListChangedType + ":" + e.NewIndex.ToString(CultureInfo.InvariantCulture));
            if (source is INotifyCollectionChanged collection)
                collection.CollectionChanged += (s, e) => _events.Add("Collection:" + e.Action);

            var removing = source.GetType().GetEvent("RemovingItem");
            if (null != removing) removing.AddEventHandler(source,
                new EventHandler<RemovingItemEventArgs>((s, e) => _events.Add("Removing")));
        }

        public IReadOnlyList<string> All => _events.ToList();

        public List<ChildChangedEventArgs> ChildArgs { get; } = new List<ChildChangedEventArgs>();

        public IReadOnlyList<string> Of(string kind) => _events.Where(e => e.StartsWith(kind + ":") || e == kind).ToList();

        public int Count(string kind) => Of(kind).Count;

        public void Clear()
        {
            _events.Clear();
            ChildArgs.Clear();
        }

        private static string Describe(ChildChangedEventArgs e)
        {
            if (null != e.PropertyChangedArgs) return e.PropertyChangedArgs.PropertyName ?? string.Empty;
            if (null != e.ListChangedArgs) return e.ListChangedArgs.ListChangedType.ToString();
            if (null != e.CollectionChangedArgs) return e.CollectionChangedArgs.Action.ToString();
            return "?";
        }
    }
}
