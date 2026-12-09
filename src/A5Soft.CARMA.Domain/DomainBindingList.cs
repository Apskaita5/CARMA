using A5Soft.CARMA.Domain.Internal;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Rules;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// This is the base class from which most business collections or lists will be derived.
    /// </summary>
    /// <typeparam name="TChild">Type of item contained in list.</typeparam>
    /// <remarks>
    /// <para>A list is never serialized: its children cross a boundary as their DTOs.</para>
    /// <para>A list holds one child per identity, live or deleted: a child whose identity another child of the list
    /// holds, or a deleted one, is refused, a new child preset with a deleted child's identity included (a key is
    /// never deleted and inserted in one save: a deleted child is added back instead). An identity preset (SetId)
    /// on a child after it was added is not checked.</para>
    /// <para>A derived list that overrides <see cref="OnAddEventHooks"/>, <see cref="OnRemoveEventHooks"/>,
    /// <see cref="OnChildChanged"/>, <see cref="SetParent"/> or <see cref="Child_PropertyChanged"/> calls the base
    /// method: without it, a child is not hooked (or not unhooked), its changes do not reach the parent, or the list
    /// loses its parent, all silently.</para>
    /// </remarks>
    public class DomainBindingList<TChild> : BindingList<TChild>, 
        INotifyChildChanged, ITrackState, IChildInternal, IBindableChildInt, IBindable, INotifyCollectionChanged
        where TChild : class, ITrackState
    {
        #region Constructors

        /// <summary>
        /// Creates a list without a parent: a working collection only (e.g. within a use case or a test).
        /// </summary>
        /// <param name="context">an app execution context, for the children the list creates
        /// (<see cref="ChildFactory"/>)</param>
        /// <remarks>A list is never domain data on its own: it has no DTO, and no use case or repository fetches or
        /// saves one. A list that is domain data lives in a parent object, in a child field, and is created with its
        /// parent (<see cref="DomainBindingList{TChild}(IDomainObject, string, IDomainContext)"/>).</remarks>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public DomainBindingList(IDomainContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            this.AllowNew = true;
            _bindingMode = context.BindingMode;

            Initialize();
        }

        /// <summary>
        /// Creates an instance of the object as a child of parent domain object.
        /// </summary>
        /// <param name="parent">a parent of the list</param>
        /// <param name="propertyName">a name of the parent entity property for the list</param>
        /// <param name="context">an app execution context, for the children the list creates
        /// (<see cref="ChildFactory"/>)</param>
        /// <exception cref="ArgumentException">the parent has no property of the name</exception>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public DomainBindingList(IDomainObject parent, string propertyName, IDomainContext context)
        {
            if (null == parent) throw new ArgumentNullException(nameof(parent));
            if (propertyName.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(propertyName));

            _context = context ?? throw new ArgumentNullException(nameof(context));

            EnsureParentProperty(parent, propertyName, nameof(propertyName));

            this.AllowNew = true;
            _bindingMode = context.BindingMode;
            SetParent(parent, propertyName);

            Initialize();
        }

        /// <summary>
        /// Creates a copy of the list.
        /// </summary>
        /// <param name="listToCopy">a list to copy</param>
        /// <param name="newParent">a (new) parent for the new list</param>
        /// <param name="copyChildMethod">a method to copy children: returns a new instance
        /// (a child belongs to one list only)</param>
        /// <exception cref="ArgumentException">the new parent has no property of the list's name, or the list copied
        /// has no parent (a root list is not copied as a child: create the list with its parent)</exception>
        [DebuggerHidden]
        [DebuggerStepThrough]
        public DomainBindingList(DomainBindingList<TChild> listToCopy, IDomainObject newParent,
            Func<TChild, TChild> copyChildMethod)
        {
            if (null == listToCopy) throw new ArgumentNullException(nameof(listToCopy));
            if (null == copyChildMethod) throw new ArgumentNullException(nameof(copyChildMethod));

            this.AllowNew = true;
            _context = listToCopy._context;
            if (null != newParent)
            {
                if (listToCopy._parentPropertyName.IsNullOrWhiteSpace()) throw new ArgumentException(
                    "The list copied has no parent property: a root list is not copied as a child; create the list " +
                    "with its parent (and the property's name) and add the copies.", nameof(newParent));
                EnsureParentProperty(newParent, listToCopy._parentPropertyName, nameof(newParent));
            }
            SetParent(newParent, listToCopy._parentPropertyName);

            // the binding settings first: the children copied get them as they are added
            this._bindingMode = listToCopy._bindingMode;
            this._notifyPropertyChangedEnabled = listToCopy._notifyPropertyChangedEnabled;
            this._notifyPropertyChangingEnabled = listToCopy._notifyPropertyChangingEnabled;

            AddRange(listToCopy.Select(c => copyChildMethod(c)), false);

            this.AllowEdit = listToCopy.AllowEdit;
            this.AllowNew = listToCopy.AllowNew;
            this.AllowRemove = listToCopy.AllowRemove;
            this.ChildFactory = listToCopy.ChildFactory;

            Initialize();
        }

        #endregion

        #region Initialize

        /// <summary>
        /// Override this method to set up event handlers so user
        /// code in a partial class can respond to events raised by
        /// generated code.
        /// </summary>
        protected virtual void Initialize()
        { /* allows subclass to initialize events before any other activity occurs */ }

        #endregion

        #region ITrackState

        private readonly IDomainContext _context;

        /// <summary>
        /// Gets the domain context the list was created in, which its children are created in too.
        /// </summary>
        /// <remarks>A list that creates its children itself (overrides <see cref="CreateNewChild"/>) creates them in
        /// this context, never in one of its own, so that their metadata and validation are the parent's.</remarks>
        protected IDomainContext Context => _context;

        /// <summary>
        /// Gets a value indicating whether this list or any child item has been changed.
        /// </summary>
        bool ITrackState.IsSelfDirty
        {
            get { return IsDirty; }
        }

        /// <summary>
        /// Gets a value indicating whether this list or any child item has been changed.
        /// </summary>
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public bool IsDirty
        {
            get
            {
                return DeletedList.Count > 0 || this.Any(c => c.IsDirty);
            }
        }

        /// <summary>
        /// Returns true if any item has been added to the list or deleted from the list.
        /// </summary>
        bool ITrackState.SelfContainsNewData
        {
            get { return ContainsNewData; }
        }

        /// <summary>
        /// Returns true if any item has been added to the list or deleted from the list.
        /// </summary>
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool ContainsNewData {
            get
            {
                // adding a new child even without data is enough to consider the collection having some new data
                return (DeletedList.Count > 0 || this.Any(c => c.IsDirty));
            }
        }

        bool ITrackState.IsSelfValid
        {
            get { return IsValid; }
        }

        /// <summary>
        /// Gets a value indicating whether all of the child items are in a valid state
        /// (have no broken validation rules).
        /// </summary>
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool IsValid
        {
            get
            {
                return !this.Any(c => !c.IsValid);
            }
        }

        bool ITrackState.HasSelfWarnings
        {
            get { return HasWarnings; }
        }

        /// <summary>
        /// Returns true if any child item has any warning level broken rules.
        /// </summary>
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool HasWarnings
        {
            get
            {
                return this.Any(c => c.HasWarnings);
            }
        }
                       
        bool ITrackState.IsDeleted
        {
            get
            {
                return false;
            }
        }

        /// <summary>
        /// Returns true if this list is both dirty and valid.
        /// </summary>
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool IsSavable
        {
            get
            {
                return (IsDirty && IsValid);
            }
        }

        string[] ITrackState.LockedProperties
            => new string[] { };


        /// <summary>
        /// Forces check of all the business rules for all the child items in the list.
        /// </summary>
        /// <param name="checkRulesForChildren">whether to invoke CheckRules method
        /// on children of the items in the list</param>
        public void CheckRules(bool checkRulesForChildren = true)
        {
            foreach (var child in this)
            {
                child.CheckRules(checkRulesForChildren);
            }
        }

        bool ITrackState.CanWriteProperty(string propertyName)
        {
            return true;
        }

        /// <inheritdoc cref="ITrackState.GetBrokenRulesTree" />
        public BrokenRulesTreeNode GetBrokenRulesTree(bool useInstanceDescription = false)
        {
            var result = new BrokenRulesTreeNode(GetParentPropertyDisplayName(), new BrokenRule[]{});

            // the children that hold a broken rule of any severity
            foreach (var statefulChild in this)
            {
                var childTree = statefulChild.GetBrokenRulesTree(useInstanceDescription);
                if (!childTree.IsEmpty) result.AddBrokenRulesForChild(childTree);
            }

            return result;
        }

        /// <inheritdoc cref="ITrackState.GetMetadata" />
        public IEntityMetadata GetMetadata()
        {
            throw new NotSupportedException();
        }

        #endregion

        #region IBindable

        private bool _notifyPropertyChangedEnabled = false;
        private bool _notifyPropertyChangingEnabled = false;
        private BindingMode _bindingMode = BindingMode.WinForms;


        /// <summary>
        /// Enables or disables INotifyPropertyChanged interface for the child instances.
        /// </summary>
        [IgnorePropertyMetadata]
        public bool NotifyPropertyChangedEnabled
        {
            get
            {
                return _notifyPropertyChangedEnabled;
            }
            set
            {
                if (_notifyPropertyChangedEnabled != value)
                {
                    _notifyPropertyChangedEnabled = value;
                    // don't disable for children as it will affect internal functions
                }
            }
        }

        /// <summary>
        /// Enables or disables INotifyPropertyChanging interface for the child instances.
        /// </summary>
        [IgnorePropertyMetadata]
        public bool NotifyPropertyChangingEnabled
        {
            get
            {
                return _notifyPropertyChangingEnabled;
            }
            set
            {
                if (_notifyPropertyChangingEnabled != value)
                {
                    _notifyPropertyChangingEnabled = value;
                    if (typeof(IBindable).IsAssignableFrom(typeof(TChild)))
                    {
                        foreach (IBindable child in this)
                        {
                            child.NotifyPropertyChangingEnabled = value;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Gets of sets a binding mode to adapt to a particular GUI framework.
        /// E.g. for WinForms binding schema there should be only one PropertyChanged event
        /// raised per range of changed properties, while for WPF binding schema an event per
        /// each property in range should be raised.
        /// </summary>
        [IgnorePropertyMetadata]
        public BindingMode BindingMode
        {
            get
            {
                return _bindingMode;
            }
            set
            {
                if (_bindingMode != value)
                {
                    _bindingMode = value;
                    if (typeof(IBindable).IsAssignableFrom(typeof(TChild)))
                    {
                        foreach (IBindable child in this)
                        {
                            child.BindingMode = value;
                        }
                    }
                }
            }
        }

        #endregion

        #region Delete and Undelete child

        private readonly List<TChild> _deletedList = new List<TChild>();
        private ReadOnlyCollection<TChild> _deletedView;

        /// <summary>
        /// Gets the child objects removed from the list that are stored: for the repository to delete.
        /// </summary>
        /// <remarks>
        /// <para>Read-only: a child gets here by its removal from the list, or, in a constructor restoring the list from
        /// its DTOs, by <see cref="RestoreDeleted"/>. A child put back into the list leaves it.</para>
        /// <para>Deletions come from the trusted side only: a merge of untrusted data removes the children not given
        /// (<see cref="Merge{TIChild}"/>), and the deleted children of an untrusted instance are never copied. A
        /// repository deletes a child row by its identity <b>and</b> its parent's, never by the identity alone.</para>
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public IReadOnlyList<TChild> DeletedList
            => _deletedView ?? (_deletedView = _deletedList.AsReadOnly());

        /// <summary>
        /// Restores the deleted children of a list rebuilt from its DTOs (in the parent's DTO constructor), for the
        /// repository to delete them: each is marked deleted and kept in <see cref="DeletedList"/>.
        /// </summary>
        /// <param name="children">the deleted children, rebuilt from their DTOs</param>
        /// <exception cref="ArgumentNullException">the children are null</exception>
        /// <exception cref="ArgumentException">the children include a null</exception>
        /// <exception cref="InvalidOperationException">the children include a new child (nothing stored to delete), a
        /// child of a list or a parent, a child given twice or deleted already, or an identity held by a child of
        /// the list or given or deleted already</exception>
        /// <remarks>All the children are checked before any is restored. Deleted children are restored from trusted
        /// data only (see <see cref="DeletedList"/>).</remarks>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void RestoreDeleted(IEnumerable<TChild> children)
        {
            if (null == children) throw new ArgumentNullException(nameof(children));

            var items = children.ToList();
            var given = new List<TChild>();
            foreach (var child in items)
            {
                if (null == child) throw new ArgumentException("The deleted children include a null.",
                    nameof(children));
                if (child is IPersisted persisted && persisted.IsNew) throw new InvalidOperationException(
                    $"Child {child} is new: a deleted child is a stored one, for the repository to delete.");
                if (child is IChild withParent && null != withParent.Parent) throw new InvalidOperationException(
                    $"Child {child} belongs to a list or a parent: a deleted child belongs to none.");
                if (_deletedList.Any(d => ReferenceEquals(d, child)) || given.Any(g => ReferenceEquals(g, child)))
                    throw new InvalidOperationException($"Child {child} is deleted already, or given twice.");
                // one child per stored identity: a row is either kept or deleted, and deleted once
                var id = IdOf(child);
                if (null != id && (this.Any(c => IdOf(c) == id) || _deletedList.Any(d => IdOf(d) == id)
                    || given.Any(g => IdOf(g) == id))) throw new InvalidOperationException(
                    $"The deleted children include identity {id}, which a child of the list holds, or which is " +
                    "deleted (or given) already.");

                given.Add(child);
            }

            foreach (var child in items)
            {
                if (child is IChildInternal childInternal) childInternal.SetRemoved(true);
                _deletedList.Add(child);
            }
        }

        private void DeleteChild(TChild child)
        {
            // the child is deleted; only a persisted one is kept for the repository to delete (a new one has nothing
            // stored, and keeping it would leave the list dirty for good)
            if (child is IChildInternal childInternal) childInternal.SetRemoved(true);
            if (!(child is IPersisted persisted) || !persisted.IsNew) _deletedList.Add(child);
        }

        /// <summary>
        /// Checks a child about to be added: not null, not in a list or a parent already, no identity held by another
        /// child, live or deleted; one removed before is put back (no longer deleted).
        /// </summary>
        private void PrepareToAdd(TChild child)
        {
            if (null == child) throw new ArgumentNullException(nameof(child), "A list holds no null children.");

            if (child is IChild withParent && null != withParent.Parent) throw new InvalidOperationException(
                ReferenceEquals(withParent.Parent, this)
                    ? $"Child {child} is in the list already."
                    : $"Child {child} belongs to another parent: remove it there first, or add a copy.");

            // one child per identity, live or deleted (checked before anything changes): two live children with one
            // identity would update (or insert) one row twice, a live and a deleted one would delete it and keep it
            var id = IdOf(child);
            if (null != id)
            {
                if (this.Any(c => !ReferenceEquals(c, child) && IdOf(c) == id)) throw new InvalidOperationException(
                    $"Child {child} has identity {id}, which another child of the list holds.");
                if (_deletedList.Any(d => !ReferenceEquals(d, child) && IdOf(d) == id))
                    throw new InvalidOperationException($"Child {child} has identity {id}, which a child deleted from " +
                        "the list holds: add that one back instead.");
            }

            // a deleted child is put back into the list that deleted it only: another list's deletion (a stored child)
            // would be deleted by one parent and kept by the other
            var deletedHere = _deletedList.Remove(child);
            if (child.IsDeleted && !deletedHere && !(child is IPersisted persisted && persisted.IsNew))
                throw new InvalidOperationException($"Child {child} is deleted from another list: add a copy (as new) " +
                    "instead of moving it.");
            if (child.IsDeleted && child is IChildInternal childInternal) childInternal.SetRemoved(false);
        }

        // the identity of an entity child; null for a new one without a preset identity, or a child of no identity
        private static DomainEntityIdentity<TChild> IdOf(TChild child) => (child as IDomainEntity<TChild>)?.Id;

        /// <summary>
        /// Returns true if the internal deleted list contains the specified child object.
        /// </summary>
        /// <param name="item">Child object to check.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public bool ContainsDeleted(TChild item)
        {
            return DeletedList.Contains(item);
        }

        #endregion

        #region Insert, Remove, Clear

        /// <summary>
        /// Set a child factory in order to enable dynamic adding of new items (<see cref="AddNewCore"/> implementation by injection).
        /// </summary>
        /// <remarks>By default the factory of <typeparamref name="TChild"/>'s constructors
        /// (<see cref="DefaultChildFactory{TChild}"/>), found once per child type and shared by every list of it.</remarks>
        public IChildFactory<TChild> ChildFactory { get; set; } =
            DefaultChildFactory<TChild>.Shared;

        protected override object AddNewCore()
        {
            var item = CreateNewChild();
            Add(item);
            return item;
        }

        /// <summary>
        /// Override this method to create a new child instance that is added to the collection. 
        /// </summary>
        /// <remarks>An override creates the child in the list's <see cref="Context"/>.</remarks>
        protected virtual TChild CreateNewChild()
        {
            if (null != ChildFactory) return ChildFactory.CreateNew(_parent, _context);
            throw new NotSupportedException(
                $"AddNewCore is not supported by {this.GetType().FullName} (CreateNewChild not implemented, ChildFactory not set)");
        }

        /// <summary>
        /// Raised when an item has been removed from the list (or the list is cleared, for each item).
        /// </summary>
        /// <remarks>
        /// <para>Raised once the removal is complete: the item is out of the list, detached (no parent) and, if
        /// stored, in <see cref="DeletedList"/>; before ListChanged and CollectionChanged.</para>
        /// <para>Not raised for an item replaced through the indexer: the replacement is one change, raised as
        /// such (ListChanged, and CollectionChanged Replace).</para>
        /// </remarks>
        public event EventHandler<RemovingItemEventArgs> RemovingItem;

        /// <summary>
        /// Raise the RemovingItem event.
        /// </summary>
        /// <param name="removedItem">A reference to the item that is being removed.
        /// </param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected void OnRemovingItem(TChild removedItem)
        {
            RemovingItem?.Invoke(this, new RemovingItemEventArgs(removedItem));
        }

        /// <inheritdoc cref="INotifyCollectionChanged.CollectionChanged" />
        /// <remarks>Raised in WPF binding mode only (<see cref="BindingMode"/>).</remarks>
        public event NotifyCollectionChangedEventHandler CollectionChanged;

        /// <summary>
        /// Raise the CollectionChanged event.
        /// </summary>
        /// <param name="args">event parameters</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected void OnCollectionChanged(NotifyCollectionChangedEventArgs args)
        {
            if (_bindingMode == BindingMode.WinForms) return;
            CollectionChanged?.Invoke(this, args);
        }


        /// <summary>
        /// Remove the item at the specified index.
        /// </summary>
        /// <param name="index">The zero-based index of the item to remove.
        /// </param>
        /// <remarks>The removal is complete (the child unhooked, detached and, if stored, in
        /// <see cref="DeletedList"/>) before any event is raised: a handler (the parent's among them) sees the list
        /// as it is after the removal.</remarks>
        protected override void RemoveItem(int index)
        {
            // cannot validate operation so hold a reference and proceed to base method that might throw
            TChild child = this[index];

            // the base method unhooks the child and raises ItemDeleted: raised below, once the removal is complete
            using (SuppressListChangedEvents)
            {
                base.RemoveItem(index);
            }

            OnRemoveEventHooks(child);

            // the child shouldn't be completely removed,
            // so copy it to the deleted list
            DeleteChild(child);
            if (child is IChildInternal childInternal) childInternal.SetParent(null, null);

            OnRemovingItem(child);

            if (RaiseListChangedEvents)
            {
                OnListChanged(new ListChangedEventArgs(ListChangedType.ItemDeleted, index));
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, child, index));
            }
        }

        /// <summary>
        /// Moves an item up in the list, i.e. new index = old index - 1.
        /// </summary>
        /// <param name="item">an item to move</param>
        public void MoveItemUp(TChild item)
        {
            if (null == item) throw new ArgumentNullException(nameof(item));

            int index = this.IndexOf(item);
            if (index < 0) throw new InvalidOperationException(
                $"Child {item.ToString()} does not belong to this list.");

            if (index == 0) return;

            Swap(index, index - 1);
        }

        /// <summary>
        /// Moves an item down in the list, i.e. new index = old index + 1.
        /// </summary>
        /// <param name="item">an item to move</param>
        public void MoveItemDown(TChild item)
        {
            if (null == item) throw new ArgumentNullException(nameof(item));

            int index = this.IndexOf(item);
            if (index < 0) throw new InvalidOperationException(
                $"Child {item.ToString()} does not belong to this list.");

            if (index == this.Count - 1) return;

            Swap(index, index + 1);
        }

        /// <summary>
        /// Swaps two items in place (no removal, so that it works when <see cref="BindingList{T}.AllowRemove"/> is
        /// false), and raises a single move.
        /// </summary>
        private void Swap(int index, int newIndex)
        {
            var item = this[index];
            var other = this[newIndex];

            using (SuppressListChangedEvents)
            {
                base.SetItem(newIndex, item);
                base.SetItem(index, other);
            }

            if (RaiseListChangedEvents)
            {
                OnListChanged(new ListChangedEventArgs(ListChangedType.ItemMoved, newIndex, index));
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(
                    NotifyCollectionChangedAction.Move, item, newIndex, index));
            }
        }


        /// <summary>
        /// Clears the collection, moving all active items to the deleted list.
        /// </summary>
        /// <remarks>The removal is complete (every child unhooked, detached and, if stored, in
        /// <see cref="DeletedList"/>) before any event is raised: <see cref="RemovingItem"/> for each child, then one
        /// reset.</remarks>
        protected override void ClearItems()
        {
            if (!this.AllowRemove) throw new InvalidOperationException("AllowRemove property is set to false, cannot clear items.");

            var children = this.ToList();

            // the base method unhooks the children (whose deletion would otherwise raise a reset each) and raises a
            // reset: raised below, once the removal is complete
            using (SuppressListChangedEvents)
            {
                base.ClearItems();
            }

            foreach (var child in children)
            {
                OnRemoveEventHooks(child);

                // the child shouldn't be completely removed,
                // so copy it to the deleted list
                DeleteChild(child);

                if (child is IChildInternal childInternal) childInternal.SetParent(null, null);
            }

            foreach (var child in children) OnRemovingItem(child);

            if (RaiseListChangedEvents)
            {
                OnListChanged(new ListChangedEventArgs(ListChangedType.Reset, -1));
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            }
        }

        /// <summary>
        /// Add a range of items to the list.
        /// </summary>
        /// <param name="range">List of items to add.</param>
        /// <param name="raiseResetEvent">whether to raise ListChangedType.Reset event for
        /// the entire range instead of ListChangedType.ItemAdded events for each item added.</param>
        /// <remarks>The items are added one by one: an item refused stops the range, and those added before it stay.
        /// With <paramref name="raiseResetEvent"/>, the reset is raised if any item was added, also when one is
        /// refused (the exception is thrown after it).</remarks>
        public void AddRange(IEnumerable<TChild> range, bool raiseResetEvent = false)
        {
            if (null == range) throw new ArgumentNullException(nameof(range));

            // enumerated once
            var items = range.ToList();

            if (raiseResetEvent)
            {
                var added = 0;
                try
                {
                    using (SuppressListChangedEvents)
                    {
                        foreach (var element in items)
                        {
                            this.Add(element);  // Add invokes InsertItem
                            added++;
                        }
                    }
                }
                finally
                {
                    // a reset: the binding and collection views of several items added at once (also of those added
                    // before an item refused, which bound views would otherwise never learn of)
                    if (added > 0 && RaiseListChangedEvents)
                    {
                        OnListChanged(new ListChangedEventArgs(ListChangedType.Reset, -1));
                        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
                    }
                }
            }
            else
            {
                foreach (var element in items)
                    this.Add(element);  // Add invokes InsertItem
            }
        }

        /// <summary>
        /// Invoked when an item is inserted into the list.
        /// </summary>
        /// <param name="index">Index of new item.</param>
        /// <param name="item">Reference to new item.</param>
        /// <remarks>The child is hooked, attached (its parent set) and given the list's binding options before any
        /// event is raised.</remarks>
        protected override void InsertItem(int index, TChild item)
        {
            PrepareToAdd(item);

            // the base method hooks the child and raises ItemAdded: raised below, once the child is attached
            using (SuppressListChangedEvents)
            {
                base.InsertItem(index, item);
            }

            OnAddEventHooks(item);
            if (item is IChildInternal ci) ci.SetParent(this, null);

            if (RaiseListChangedEvents)
            {
                OnListChanged(new ListChangedEventArgs(ListChangedType.ItemAdded, index));
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, item, index));
            }
        }

        /// <summary>
        /// Replaces the item at the specified index with
        /// the specified item, first moving the original
        /// item to the deleted list.
        /// </summary>
        /// <param name="index">The zero-based index of the item to replace.</param>
        /// <param name="item">
        /// The new value for the item at the specified index.
        /// </param>
        /// <remarks>
        /// <para>The replacement is complete (the old child unhooked, detached and, if stored, in
        /// <see cref="DeletedList"/>; the new one hooked and attached) before any event is raised.</para>
        /// <para>Raised as ListChanged ItemChanged (for the bindings), CollectionChanged Replace (WPF), and ChildChanged
        /// with the list as the child object and CollectionChanged Replace as its arguments: a parent learns of a
        /// replacement by ChildChanged, as it ignores ItemChanged (an item's own changes reach it by ChildChanged
        /// too).</para>
        /// </remarks>
        protected override void SetItem(int index, TChild item)
        {
            if (ReferenceEquals(this[index], item)) return;

            // replacing an item removes the one replaced
            if (!this.AllowRemove) throw new InvalidOperationException(
                "AllowRemove property is set to false, cannot replace items.");

            PrepareToAdd(item);

            var child = this[index];

            // the base method moves its hook to the new child (the old one's deletion would otherwise raise a reset)
            // and raises ItemChanged: raised below, once the replacement is complete
            using (SuppressListChangedEvents)
            {
                base.SetItem(index, item);
            }

            if (null != child)
            {
                OnRemoveEventHooks(child);
                DeleteChild(child);
                if (child is IChildInternal ciOld) ciOld.SetParent(null, null);
            }

            OnAddEventHooks(item);
            if (item is IChildInternal ciNew) ciNew.SetParent(this, null);

            if (RaiseListChangedEvents)
            {
                var replaced = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, item, child,
                    index);
                OnListChanged(new ListChangedEventArgs(ListChangedType.ItemChanged, index));
                OnCollectionChanged(replaced);
                OnChildChanged(new ChildChangedEventArgs(this, null, replaced));
            }
        }

        /// <summary>
        /// merges children data from an untrusted source into the list
        /// </summary>
        /// <typeparam name="TIChild">type of child item domain interface</typeparam>
        /// <param name="childrenByInterface">children data from an untrusted source</param>
        /// <param name="mergeChild">method to merge untrusted data into a child item; for a new child with a preset
        /// identity, it presets the identity too (the child's own <see cref="DomainEntity{T}.SetId"/>)</param>
        /// <exception cref="ArgumentException">the children to merge include a null</exception>
        /// <exception cref="InvalidOperationException">the children to merge include an existing child without an identity,
        /// an identity more than once, or a new child preset with the identity of an existing or a deleted one; or a new
        /// child, which the list cannot create (no <see cref="ChildFactory"/>)</exception>
        /// <remarks>
        /// <para>The data is checked before anything changes. A new child may have an identity preset for its insert, which
        /// must be no existing child's (and which the child type must allow,
        /// <see cref="DomainEntity{T}.AllowPresetIdentity"/>). No identity is given twice.</para>
        /// <para>An existing child that is not one of this list's is ignored: it may have been deleted meanwhile.</para>
        /// <para>Merges into a trusted list: its deletions (<see cref="DeletedList"/>) are the children it had that are
        /// not given, never those of the untrusted data.</para>
        /// <para>A child of this list not given is removed (if <see cref="BindingList{T}.AllowRemove"/>); a new
        /// child is added (if <see cref="BindingList{T}.AllowNew"/>). A new child of this list is never matched.</para>
        /// </remarks>
        public virtual void Merge<TIChild>(IList<TIChild> childrenByInterface, Action<TChild, TIChild> mergeChild)
            where TIChild : IDomainEntity<TChild>
        {
            if (null == childrenByInterface) throw new ArgumentNullException(nameof(childrenByInterface));
            if (null == mergeChild) throw new ArgumentNullException(nameof(mergeChild));
            if (!typeof(IDomainEntity<TChild>).IsAssignableFrom(typeof(TChild))) throw new InvalidOperationException(
                $"Can only merge domain object lists for children that implement IDomainEntity while {typeof(TChild).FullName} does not.");

            var own = this.Cast<IDomainEntity<TChild>>()
                .Where(c => !c.IsNew && null != c.Id)
                .ToDictionary(c => c.Id, c => (TChild)c);
            var given = new HashSet<DomainEntityIdentity<TChild>>();

            // the untrusted data is checked before anything changes
            foreach (var iChild in childrenByInterface)
            {
                if (null == iChild) throw new ArgumentException("The children to merge include a null.",
                    nameof(childrenByInterface));

                if (iChild.IsNew)
                {
                    // a new child, maybe with an identity preset for its insert: no existing child's, nor given twice
                    if (null == iChild.Id) continue;
                    // one identity per list: neither an existing child's (kept or removed by this merge) nor a
                    // deleted one's
                    if (own.ContainsKey(iChild.Id) || _deletedList.Any(d => IdOf(d) == iChild.Id))
                        throw new InvalidOperationException($"The children to merge include a new child preset with " +
                            $"identity {iChild.Id}, which is an existing or a deleted child's.");
                }
                else
                {
                    if (null == iChild.Id) throw new InvalidOperationException(
                        "The children to merge include an existing child without an identity.");
                }

                if (null != iChild.Id && !given.Add(iChild.Id)) throw new InvalidOperationException(
                    $"The children to merge include {iChild.Id} more than once.");
            }

            // a new child is created by the list: checked before anything changes, so that a merge does not stop halfway
            if (this.AllowNew && null == ChildFactory && !CreatesOwnChildren()
                && childrenByInterface.Any(c => c.IsNew)) throw new InvalidOperationException(
                $"The children to merge include a new child, which {GetType().FullName} cannot create: no " +
                $"{nameof(ChildFactory)} is set (and {nameof(CreateNewChild)} is not overridden).");

            // existing children: merged, or removed if not given (a new child of this list is never matched)
            for (int i = this.Count-1; i > -1; i--)
            {
                var currentAtIndex = ((IDomainEntity<TChild>)this[i]);
                var source = currentAtIndex.IsNew || null == currentAtIndex.Id ?
                    default : childrenByInterface.FirstOrDefault(c => !c.IsNew && c.Id == currentAtIndex.Id);

                if (null != source) mergeChild(this[i], source);
                else if (this.AllowRemove) RemoveAt(i);
            }

            // new children
            if (this.AllowNew)
            {
                foreach (var iChild in childrenByInterface.Where(c => c.IsNew))
                {
                    var newItem = this.AddNew();
                    mergeChild(newItem, iChild);
                    // committed: a pending new item would be removed by a CancelNew (e.g. a bound grid's)
                    this.EndNew(this.IndexOf(newItem));
                }
            }
        }

        // whether a derived list creates its children itself (CreateNewChild or AddNewCore overridden)
        private bool CreatesOwnChildren()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            return GetType().GetMethod(nameof(CreateNewChild), flags, null, Type.EmptyTypes, null)?.DeclaringType
                    != typeof(DomainBindingList<TChild>)
                || GetType().GetMethod(nameof(AddNewCore), flags, null, Type.EmptyTypes, null)?.DeclaringType
                    != typeof(DomainBindingList<TChild>);
        }

        /// <summary>
        /// Method invoked when events are hooked for a child
        /// object.
        /// </summary>
        /// <param name="item">Reference to child object.</param>
        [EditorBrowsable(EditorBrowsableState.Never)]
        protected virtual void OnAddEventHooks(TChild item)
        {
            if (item is INotifyPropertyChanged npc && null != npc)
                npc.PropertyChanged += Child_PropertyChanged;

            if (item is INotifyChildChanged ncc && null != ncc)
                ncc.ChildChanged += Child_Changed;

            if (item is IBindable bindableItem)
            {
                bindableItem.NotifyPropertyChangingEnabled = _notifyPropertyChangingEnabled;
                bindableItem.BindingMode = _bindingMode;
                bindableItem.NotifyPropertyChangedEnabled = true;
            }
        }

        /// <summary>
        /// Method invoked when events are unhooked for a child object.
        /// </summary>
        /// <param name="item">Reference to child object.</param>
        [EditorBrowsable(EditorBrowsableState.Never)]
        protected virtual void OnRemoveEventHooks(TChild item)
        {
            if (item is INotifyPropertyChanged npc && null != npc)
                npc.PropertyChanged -= Child_PropertyChanged;

            if (item is INotifyChildChanged ncc && null != ncc)
                ncc.ChildChanged -= Child_Changed;
        }

        #endregion

        #region Cascade child events

        private EventHandler<ChildChangedEventArgs> _childChangedHandlers;

        /// <summary>
        /// Event raised when a child object has been changed.
        /// </summary>
        public event EventHandler<ChildChangedEventArgs> ChildChanged
        {
            add
            {
                _childChangedHandlers = (EventHandler<ChildChangedEventArgs>)
                  System.Delegate.Combine(_childChangedHandlers, value);
            }
            remove
            {
                _childChangedHandlers = (EventHandler<ChildChangedEventArgs>)
                  System.Delegate.Remove(_childChangedHandlers, value);
            }
        }

        /// <summary>
        /// Raises the ChildChanged event, indicating that a child object has been changed.
        /// </summary>
        /// <param name="e">ChildChangedEventArgs object. </param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected virtual void OnChildChanged(ChildChangedEventArgs e)
        {
            _childChangedHandlers?.Invoke(this, e);
        }

        /// <summary>
        /// Creates a ChildChangedEventArgs and raises the event.
        /// </summary>
        private void RaiseChildChanged(object childObject, PropertyChangedEventArgs propertyArgs, 
            ListChangedEventArgs listArgs)
        {
            ChildChangedEventArgs args = new ChildChangedEventArgs(childObject, propertyArgs, listArgs);
            OnChildChanged(args);
        }


        /// <summary>
        /// Handles any PropertyChanged event from a child object and echoes it up as a ChildChanged event (the list's
        /// own ItemChanged is raised by <see cref="BindingList{T}"/>, which hooks its items itself).
        /// </summary>
        /// <param name="sender">Object that raised the event.</param>
        /// <param name="e">Property changed args.</param>
        /// <remarks>A child's state announcements (WPF: IsDirty, IsValid, IsSavable, HasWarnings) are not echoed: they
        /// are for its bindings, and the change that caused them is echoed already. The list's ItemChanged is still
        /// raised for them, so that a grid column bound to an item's state refreshes.</remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        protected virtual void Child_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (StateProperties.IsAnnouncement(sender, e)) return;
            RaiseChildChanged(sender, e, null);
        }

        /// <summary>
        /// Handles any ChildChanged event from a child object and echoes it up as a ChildChanged event (its arguments
        /// as they are: a list change or a collection change, e.g. a replacement, of a grandchild list).
        /// </summary>
        private void Child_Changed(object sender, ChildChangedEventArgs e)
        {
            OnChildChanged(e);
        }

        #endregion

        #region Parent/Child link

        private IDomainObject _parent;
        private string _parentPropertyName;


        /// <inheritdoc cref="IChild.Parent" />
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        [IgnorePropertyMetadata]
        public IDomainObject Parent
            => _parent;

        /// <inheritdoc cref="ITrackState.IsChild" />
        /// <remarks>A list with a parent (<see cref="Parent"/>).</remarks>
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public bool IsChild
            => null != _parent;


        /// <summary>
        /// Used by BusinessListBase as a child object is created to tell the child object about its parent.
        /// </summary>
        /// <param name="parent">A reference to the parent collection object.</param>
        /// <param name="parentPropertyName">a name of the parent property for the list</param>
        protected virtual void SetParent(IDomainObject parent, string parentPropertyName)
        {
            _parent = parent;
            _parentPropertyName = parentPropertyName ?? string.Empty;
        }

        void IChildInternal.SetParent(IDomainObject parent, string parentPropertyName)
        {
            SetParent(parent, parentPropertyName);
        }

        /// <inheritdoc cref="IBindableChildInt.UpdateBindingOptions(IBindable)" />
        void IBindableChildInt.UpdateBindingOptions(IBindable parent)
        {
            NotifyPropertyChangingEnabled = parent.NotifyPropertyChangingEnabled;
            BindingMode = parent.BindingMode;
            NotifyPropertyChangedEnabled = true;
        }

        private void EnsureParentProperty(IDomainObject parent, string propertyName, string parameterName)
        {
            if (!_context.ValidationProvider.GetValidationEngine(parent.GetType()).EntityMetadata
                .HasProperty(propertyName)) throw new ArgumentException(
                $"Type {parent.GetType().FullName} has no property {propertyName} for the list: the name is of the " +
                "property exposing the list, e.g. nameof(Lines).", parameterName);
        }

        private string GetParentPropertyDisplayName()
        {
            if (null != _parent && !_parentPropertyName.IsNullOrWhiteSpace())
            {
                var parentMetata = _context.ValidationProvider
                    .GetValidationEngine(_parent.GetType()).EntityMetadata;
                var propMetadata = parentMetata.GetPropertyMetadata(_parentPropertyName);

                // a property without metadata ([IgnorePropertyMetadata]) is shown by its name
                return null == propMetadata ? _parentPropertyName.SplitCamelCase() : propMetadata.GetDisplayName();
            }

            return string.Empty;
        }

        /// <summary>
        /// A list has no deleted state of its own (<see cref="ITrackState.IsDeleted"/> is always false): nothing to mark.
        /// </summary>
        void IChildInternal.SetRemoved(bool removed) {}

        #endregion


        /// <summary>
        /// Use this object to suppress ListChangedEvents for an entire code block.
        /// May be nested in multiple levels for the same object.
        /// </summary>
        public IDisposable SuppressListChangedEvents
        {
            get { return new SuppressListChangedEventsClass<TChild>(this); }
        }

        /// <summary>
        /// Handles the suppressing of raising ChangedEvents when altering the content of an ObservableBindingList.
        /// Will be instantiated by a factory property on the ObservableBindingList implementation.
        /// </summary>
        /// <typeparam name="TC">The type of the C.</typeparam>
        class SuppressListChangedEventsClass<TC> : IDisposable
        {
            private readonly BindingList<TC> _businessObject;
            private readonly bool _initialRaiseListChangedEvents;

            public SuppressListChangedEventsClass(BindingList<TC> businessObject)
            {
                this._businessObject = businessObject;
                _initialRaiseListChangedEvents = businessObject.RaiseListChangedEvents;
                businessObject.RaiseListChangedEvents = false;
            }

            public void Dispose()
            {
                _businessObject.RaiseListChangedEvents = _initialRaiseListChangedEvents;
            }
        }
    }
}