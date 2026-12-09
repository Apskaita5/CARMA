using A5Soft.CARMA.Domain.ChildrenManager;
using A5Soft.CARMA.Domain.Internal;
using A5Soft.CARMA.Domain.Math;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Rules;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// a base class for all domain objects that needs to track their state
    /// </summary>
    /// <typeparam name="T">type of the domain entity implementation</typeparam>
    /// <remarks>
    /// <para>Inherit from this class for entities that have no identity (only one instance per domain, e.g. some common
    /// settings) and no auditing functionality. Domain objects cannot contain new-hidden properties or methods. A domain object is
    /// never serialized: its state crosses a boundary as its DTO.</para>
    /// <para>Conventions that no convention rule can check (the checked ones: <see cref="Conventions.CarmaRules"/>):</para>
    /// <list type="bullet">
    /// <item><b>Untrusted instances.</b> An object rebuilt from a client's DTO (as the data portal delivers it) is
    /// untrusted: its identity, state flags, lookups and deleted children are claims. A use case creates a trusted
    /// instance (a new one, or the stored one fetched with the same row-level authorization as a fetch), merges the
    /// untrusted data into it through the property setters, and never saves the untrusted instance or its DTO.</item>
    /// <item><b>Validate before saving.</b> Rules run when a property changes, so a new, copied or rebuilt object
    /// reports <see cref="IsValid"/> true until <see cref="CheckRules"/> runs. After a merge, the root's
    /// <see cref="CheckRules"/> (which cascades) runs before <see cref="IsSavable"/> is trusted.</item>
    /// <item><b>Constructors.</b> <see cref="Initialize"/> runs in the base constructor, before the derived
    /// constructor's body: no derived field is assigned yet. DTO and copy constructors assign fields directly (never
    /// through the setters, which would mark the object dirty, nor <see cref="PropertyHasChanged"/>), then call
    /// <see cref="RegisterCurrentChildValues"/>.</item>
    /// <item><b>Lifetime.</b> A domain object belongs to one request (one user) and one thread: it is not thread safe.
    /// It is never kept in a singleton service, a static field or a shared cache (lookups have their own cache).</item>
    /// <item><b>Binding.</b> <see cref="BindableBase.NotifyPropertyChangedEnabled"/> is off for a root until the UI
    /// turns it on (children are turned on by their parent). A long-lived subscriber to an object's events
    /// unsubscribes, or it keeps the object alive. <see cref="BindableBase.SuspendBindings"/> is for domain code, not
    /// the GUI level: nothing is raised when it ends. In WPF binding mode, <see cref="IsDirty"/>, <see cref="IsValid"/>,
    /// <see cref="IsSavable"/> and <see cref="HasWarnings"/> are announced (PropertyChanged) when they change, by a
    /// property change, a rule check or a child change; in WinForms mode any PropertyChanged refreshes every binding
    /// of the object, them included.</item>
    /// <item><b>Overriding.</b> An override of a framework method that does work of its own calls the base method:
    /// <see cref="OnChildChanged"/>, <see cref="MarkNew"/>, <c>MarkOld</c> (an entity's), <see cref="SetParent"/>,
    /// <see cref="PropertyHasChanged"/>, <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>,
    /// <see cref="CheckObjectRules"/>, <see cref="OnBindingModeChanged"/>,
    /// <see cref="OnNotifyPropertyChangedEnabledChanged"/>, <see cref="OnNotifyPropertyChangingEnabledChanged"/>,
    /// <see cref="BindableBase.OnPropertyChanged"/>, <see cref="BindableBase.OnPropertiesChanged"/> and
    /// <see cref="OnUnknownPropertyChanged"/>. Without it, changes stop reaching the parent, children keep stale
    /// binding options, rules are not checked or nothing is announced, all silently. An override of a state
    /// property (<see cref="IsDirty"/>, <see cref="IsValid"/>, <see cref="IsSavable"/>, <see cref="HasWarnings"/>,
    /// <see cref="ContainsNewData"/>) adds to the base property's value (e.g. <c>base.IsValid &amp;&amp; …</c>), never
    /// replaces it: a replacement drops the broken rules and the children's state, and an invalid object
    /// saves.</item>
    /// </list>
    /// </remarks>
    public abstract class DomainObject<T>
        : BindableBase, ITrackState, IChildInternal, IBindableChildInt, INotifyChildChanged, IDataErrorInfo
        where T : DomainObject<T>
    {
        #region Constructors

        /// <summary>
        /// Creates a new instance of the object.
        /// </summary>
        [DebuggerHidden]
        [DebuggerStepThrough]
        protected DomainObject(IDomainContext context)
        {
            if (null == context) throw new ArgumentNullException(nameof(context));

            // the managers first: setting the binding mode notifies the children manager
            _brokenRules = new BrokenRulesManager<T>((T)this, context.ValidationProvider);
            _childrenManager = new ChildrenManager<T>((T)this);
            BindingMode = context.BindingMode;

            Initialize();
        }

        /// <summary>
        /// Creates a new domain object based on another one ("copy as new", e.g. copy an invoice): a new instance,
        /// dirty, not deleted and not a child, whatever the state of the object copied.
        /// </summary>
        /// <param name="objectToCopy">a domain object to copy</param>
        /// <remarks>
        /// <para>A derived copy constructor copies only what the new instance can safely reuse (never an identity,
        /// audit data or state), copies its child lists as new children, and calls
        /// <see cref="RegisterCurrentChildValues"/> after assigning its child fields.</para>
        /// <para>A copy keeps its source's scope: its validation engine (and the scoped rules it resolved, e.g. a
        /// tenant's national id or VAT rules), metadata and context. Copy within one scope only: for another user or
        /// tenant, create a new object in that scope and merge the data into it.</para>
        /// <para>A copy is not validated: its rule state is its source's until <see cref="CheckRules"/> runs.</para>
        /// </remarks>
        [DebuggerHidden]
        [DebuggerStepThrough]
        protected DomainObject(T objectToCopy)
        {
            if (null == objectToCopy) throw new ArgumentNullException(nameof(objectToCopy));

            // the managers first: setting the binding mode notifies the children manager
            _brokenRules = objectToCopy.RulesManager.CreateForParent((T)this);
            _childrenManager = new ChildrenManager<T>((T)this);
            BindingMode = objectToCopy.BindingMode;

            Initialize();
        }

        #endregion

        #region Initialize

        /// <summary>
        /// Override this method to set up event handlers so user code in a partial class
        /// can respond to events raised by generated code.
        /// </summary>
        /// <remarks>Runs in the base constructor, before the derived constructor's body: no derived field is assigned
        /// yet. Child fields are registered by the derived constructor (<see cref="RegisterCurrentChildValues"/>).</remarks>
        protected virtual void Initialize()
        { /* allows subclass to initialize events before any other activity occurs */ }

        #endregion

        #region IsDeleted, IsDirty, IsValid, IsSavable, ContainsNewData, HasWarnings, BrokenRules

        // keep track of whether we are deleted or dirty (an entity's IsNew is a flag of DomainEntity)
        private bool _isDeleted;
        private bool _containsNewData;
        private bool _isDirty = true;
        private static readonly string[] _noLockedProperties = new string[] { };
        private BrokenRulesManager<T> _brokenRules;
        private int _suspendValidation = 0;


        private BrokenRulesManager<T> RulesManager => _brokenRules;

        /// <inheritdoc cref="ITrackState.IsDeleted" />
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public bool IsDeleted
            => _isDeleted;

        /// <inheritdoc cref="ITrackState.IsDirty" />
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool IsDirty
            => IsSelfDirty || _childrenManager.IsDirty();

        /// <inheritdoc cref="ITrackState.IsSelfDirty" />
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool IsSelfDirty
            => _isDirty;

        /// <inheritdoc cref="ITrackState.ContainsNewData" />
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool ContainsNewData
            => SelfContainsNewData || _childrenManager.ContainsNewData();

        /// <inheritdoc cref="ITrackState.SelfContainsNewData" />
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool SelfContainsNewData
            => _containsNewData;


        /// <summary>
        /// Marks the object as being a new object. This also marks the object
        /// as being dirty and ensures that it is not marked for deletion.
        /// </summary>
        /// <remarks>
        /// If you override this method, make sure to call the base
        /// implementation after executing your new code.
        /// </remarks>
        protected virtual void MarkNew()
        {
            _isDeleted = false;
            _isDirty = true;
            _containsNewData = false;
            OnUnknownPropertyChanged();
        }

        /// <summary>
        /// Marks an object for deletion. This also marks the object as being dirty.
        /// </summary>
        /// <remarks>
        /// You should call this method in your business logic in the  case that you want
        /// to have the object deleted when it is saved to the database.
        /// </remarks>
        protected void MarkDeleted()
        {
            _isDeleted = true;
            MarkDirty();
        }

        /// <summary>
        /// Marks an object as being dirty, or changed.
        /// </summary>
        /// <remarks>
        /// <para>
        /// You should call this method in your business logic any time
        /// the object's internal data changes. 
        /// </para><para>
        /// Marking an object as dirty does two things. First it ensures  that the object will be properly saved.
        /// Second, it causes to tell Windows Forms data binding that the object's data has changed
        /// so any bound controls will update to reflect the new values.
        /// </para>
        /// </remarks>
        protected void MarkDirty()
        {
            MarkDirty(false);
        }

        /// <summary>
        /// Marks an object as being dirty, or changed.
        /// </summary>
        /// <param name="suppressEvent">
        /// true to supress the PropertyChanged event that is otherwise
        /// raised to indicate that the object's state has changed.
        /// </param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected void MarkDirty(bool suppressEvent)
        {
           _isDirty = true;
           _containsNewData = true;
            if (!suppressEvent) OnUnknownPropertyChanged();
        }

        /// <summary>
        /// Performs processing required when a property has changed.
        /// </summary>
        /// <param name="propertyName">Property that has changed.</param>
        /// <remarks>
        /// This method calls CheckRules(propertyName), MarkDirty and  OnPropertyChanged(propertyName).
        /// MarkDirty is called such that no event is raised for IsDirty, so only the specific
        /// property changed event for the current property is raised.
        /// </remarks>
        protected virtual void PropertyHasChanged(string propertyName)
        {
            BeginStateChange(true);
            try
            {
                MarkDirty(true);
                CheckPropertyRules(propertyName);
            }
            finally
            {
                EndStateChange();
            }
        }

        /// <summary>
        /// Performs processing required when a range of properties have changed.
        /// </summary>
        /// <param name="propertyNames">Property that has changed.</param>
        /// <remarks>
        /// This method calls MarkDirty once, CheckRules(propertyName) for every property
        /// and OnPropertiesChanged(affectedProps) once for all affected properties.
        /// MarkDirty is called such that no event is raised for IsDirty, so only the specific
        /// property changed event for the current property is raised.
        /// </remarks>
        protected virtual void PropertiesHaveChanged(params string[] propertyNames)
        {
            BeginStateChange(true);
            try
            {
                MarkDirty(true);
                CheckPropertyRules(propertyNames);
            }
            finally
            {
                EndStateChange();
            }
        }

        /// <summary>
        /// Check rules for the property and notifies UI of properties that may have changed.
        /// </summary>
        /// <param name="propertyNames">The properties to check the rules for.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected virtual void CheckPropertyRules(params string[] propertyNames)
        {
            if (null == propertyNames || propertyNames.Length < 1)
                throw new ArgumentNullException(nameof(propertyNames));

            BeginStateChange(true);
            try
            {
                // suspended validation checks no rules, but bound controls still learn of the change
                if (_suspendValidation > 0)
                {
                    OnPropertiesChanged(propertyNames);
                    return;
                }

                var affectedProps = new HashSet<string>(StringComparer.Ordinal);
                foreach (var propertyName in propertyNames)
                {
                    foreach (var affectedProp in RulesManager.CheckPropertyRules(propertyName))
                    {
                        _ = affectedProps.Add(affectedProp);
                    }
                }
                OnPropertiesChanged(affectedProps.Distinct().ToArray());
            }
            finally
            {
                EndStateChange();
            }
        }

        /// <summary>
        /// Check object rules and notifies UI of properties that may have changed. 
        /// </summary>
        protected virtual void CheckObjectRules()
        {
            BeginStateChange(true);
            try
            {
                RulesManager.CheckObjectRules();

                if (BindingMode == BindingMode.WinForms)
                {
                    OnUnknownPropertyChanged();
                }
                else
                {
                    OnPropertiesChanged(RulesManager.Metadata.PropertyNames.ToArray());
                }
            }
            finally
            {
                EndStateChange();
            }
        }

        /// <inheritdoc cref="ITrackState.CheckRules" />
        public void CheckRules(bool checkRulesForChildren = true)
        {
            CheckObjectRules();
            if (checkRulesForChildren) _childrenManager.CheckRules();
        }

        /// <summary>
        /// Forces the object's IsDirty and ContainsNewData flags to false.
        /// </summary>
        /// <remarks>
        /// This method is normally called automatically and is not intended to be called manually.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected void MarkClean()
        {
            _isDirty = false;
            _containsNewData = false;
            OnUnknownPropertyChanged();
        }

        /// <inheritdoc cref="ITrackState.IsSavable" />
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool IsSavable
            => IsDeleted || IsDirty && IsValid;   // a deletion stores no data to validate

        /// <inheritdoc cref="ITrackState.IsValid" />
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool IsValid
        {
            get { return IsSelfValid && _childrenManager.IsValid(); }
        }

        /// <inheritdoc cref="ITrackState.IsSelfValid" />
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool IsSelfValid 
            => RulesManager.ErrorCount < 1;

        /// <inheritdoc cref="ITrackState.HasWarnings" />
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool HasWarnings
        {
            get { return HasSelfWarnings || _childrenManager.HasWarnings(); }
        }

        /// <inheritdoc cref="ITrackState.HasSelfWarnings" />
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual bool HasSelfWarnings
            => RulesManager.WarningCount > 0;

        /// <summary>
        /// Gets a collection of broken rules for the domain entity.
        /// </summary>
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public BrokenRules BrokenRules
            => RulesManager;

        /// <inheritdoc cref="ITrackState.LockedProperties" />
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public virtual string[] LockedProperties
            => _noLockedProperties;


        /// <inheritdoc cref="ITrackState.GetBrokenRulesTree" />
        public BrokenRulesTreeNode GetBrokenRulesTree(bool useInstanceDescription = false)
        {
            string description;

            if (useInstanceDescription)
            {
                description = this.ToString();
            }
            else
            {
                // because if it has state (is editable) yet has no identity,
                // than it's a singleton domain entity, i.e. always old
                var isNew = (this as IDomainEntity<T>)?.IsNew ?? false;
                description = isNew
                    ? RulesManager.Metadata.GetDisplayNameForNew()
                    : RulesManager.Metadata.GetDisplayNameForOld();
            }

            var result = new BrokenRulesTreeNode(description, RulesManager.ToCollection());
            _childrenManager.AddChildrenBrokenRules(result);

            return result;
        }

        /// <inheritdoc cref="ITrackState.GetMetadata" />
        public IEntityMetadata GetMetadata() => _brokenRules.Metadata;

        /// <inheritdoc cref="ITrackState.CanWriteProperty" />
        /// <remarks>Reads <see cref="LockedProperties"/> once per call (it may change with the object's state); null is
        /// taken as no locked properties.</remarks>
        public virtual bool CanWriteProperty(string propertyName)
        {
            var locked = LockedProperties;
            if (null == locked || locked.Length < 1) return true;
            return !locked.Contains(propertyName?.Trim() ?? string.Empty);
        }

        /// <summary>
        /// apply with using pattern to temporally disable validation
        /// </summary>
        public IDisposable SuspendValidation() => new SuspendValidationInt<DomainObject<T>>(this);

        #endregion

        #region Delete

        /// <summary>
        /// Marks the object for deletion. The object will be deleted as part of the
        /// next save operation.
        /// </summary>
        /// <remarks>
        /// <para>This method is part of the support for deferred deletion, where an object
        /// can be marked for deletion, but isn't actually deleted until the object
        /// is saved to the database. This method is called by the UI developer to
        /// mark the object for deletion.</para>
        /// <para>Refused for a child (<see cref="IsChild"/>): a child is deleted by removing it from its list. A child
        /// removed from its parent (a field set to another value or null) is detached, a root: it can be deleted, and
        /// is then held by no child field or list (a deleted child is refused).</para>
        /// </remarks>
        /// <exception cref="NotSupportedException">the object is a child</exception>
        public virtual void Delete()
        {
            if (this.IsChild)
                throw new NotSupportedException("Method Delete is not applicable for child entity.");

            MarkDeleted();
        }

        /// <summary>
        /// Called by the list holding the child when the child is removed (marked deleted, for the repository to
        /// delete it) or put back (no longer deleted).
        /// </summary>
        void IChildInternal.SetRemoved(bool removed)
        {
            if (removed)
            {
                MarkDeleted();
            }
            else if (_isDeleted)
            {
                _isDeleted = false;
                OnUnknownPropertyChanged();
            }
        }

        #endregion

        #region IDataErrorInfo

        [IgnorePropertyMetadata]
        string IDataErrorInfo.Error
        {
            get
            {
                if (!IsSelfValid)
                    return RulesManager.ToString(RuleSeverity.Error);
                return string.Empty;
            }
        }

        [IgnorePropertyMetadata]
        string IDataErrorInfo.this[string columnName]
        {
            get
            {
                if (!IsSelfValid) return RulesManager
                    .GetFirstBrokenRule(columnName ?? string.Empty)?
                    .Description ?? string.Empty;
                return string.Empty;
            }
        }

        #endregion

        #region Parent/Child link

        private IDomainObject _parent;


        /// <inheritdoc cref="IChild.Parent" />
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        [IgnorePropertyMetadata]
        public IDomainObject Parent 
            => _parent;

        /// <inheritdoc cref="ITrackState.IsChild" />
        /// <remarks>An object with a parent (<see cref="Parent"/>): a child removed from its parent is no child.</remarks>
        [Browsable(false)]
        [IgnorePropertyMetadata]
        public bool IsChild
            => null != _parent;


        /// <summary>
        /// Used by BusinessListBase as a child object is created to tell the child object about its parent.
        /// </summary>
        /// <param name="parent">A reference to the parent collection object.</param>
        protected virtual void SetParent(IDomainObject parent)
        {
            _parent = parent;
        }

        /// <inheritdoc cref="IChildInternal.SetParent" />
        void IChildInternal.SetParent(IDomainObject parent, string parentPropertyName)
        {
            SetParent(parent);
        }

        /// <inheritdoc cref="IBindableChildInt.UpdateBindingOptions(IBindable)" />
        void IBindableChildInt.UpdateBindingOptions(IBindable parent)
        {
            NotifyPropertyChangingEnabled = parent.NotifyPropertyChangingEnabled;
            BindingMode = parent.BindingMode;
            NotifyPropertyChangedEnabled = true;
        }

        #endregion

        #region Child bindings

        private ChildrenManager<T> _childrenManager;

        /// <summary>
        /// Registers current child fields values.
        /// Should be invoked in a constructor after the initialization is completed.
        /// </summary>
        /// <exception cref="InvalidOperationException">a child belongs to another object, is deleted, or is held by two
        /// child fields</exception>
        protected void RegisterCurrentChildValues() => _childrenManager.RestoreEventHooks();

        /// <summary>
        /// Child field setter that shall be used to set (init or replace) child object fields, e.g. in a constructor,
        /// without marking the object dirty or checking rules (use <see cref="SetChildPropertyValue{TValue}"/> for a
        /// change). The field is the one marked [ChildField] for the property; its types:
        /// 1. BindableBase;
        /// 2. ITrackState;
        /// 3. Any other class type if its state should be tracked by hooking into its events and
        /// it implements INotifyPropertyChanging, NotifyPropertyChanged,  IBindingList or INotifyCollectionChanged.
        /// </summary>
        /// <typeparam name="TValue">a type of the child object</typeparam>
        /// <param name="propertyName">the name of the property the child field is marked [ChildField] for (passed: a
        /// constructor is no property)</param>
        /// <param name="field">the child field (passed by ref)</param>
        /// <param name="newValue">new field value</param>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">no field is marked [ChildField] for the property, or the field
        /// passed is not that one; or the child belongs to another object, is deleted, or is held by another child
        /// field</exception>
        protected void SetChildField<TValue>(string propertyName, ref TValue field, TValue newValue)
            where TValue : class
        {
            if (propertyName.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(propertyName));
            _childrenManager.EnsureFieldFor(propertyName, field);
            _childrenManager.EnsureFree(propertyName, newValue);

            _childrenManager.UnregisterChildValueFor(propertyName);

            field = newValue;

            _childrenManager.RegisterChildValueFor(propertyName);
        }

        #region Bubbling event Hooks

        /// <summary>
        /// Enables or disables child binding support for INotifyPropertyChanging
        /// when this setting is changed for this instance of domain entity.
        /// </summary>
        protected override void OnNotifyPropertyChangingEnabledChanged()
        {
            _childrenManager?.OnBindingOptionsChanged();
        }

        /// <summary>
        /// Enables or disables winforms binding support for INotifyPropertyChanged
        /// when this setting is changed for this instance of domain entity.
        /// (one event per property group)
        /// </summary>
        protected override void OnBindingModeChanged()
        {
            _announcedState = null;
            _childrenManager?.OnBindingOptionsChanged();
        }

        /// <summary>
        /// Enables or disables child binding support for INotifyPropertyChanged
        /// when this setting is changed for this instance of domain entity.
        /// </summary>
        /// <remarks>Cannot turn of INotifyPropertyChanged support for children
        /// that are hooked on this instance as that would likely impede internal functioning,
        /// e.g. loosing track of invoice items renders impossible to keep subtotals.</remarks>
        protected override void OnNotifyPropertyChangedEnabledChanged()
        {
            _childrenManager?.OnBindingOptionsChanged();
        }

        #endregion

        #region Child Change Notification

        private EventHandler<ChildChangedEventArgs> _childChangedHandlers;

        /// <summary>
        /// Event raised when a child object has been changed.
        /// </summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design",
          "CA1062:ValidateArgumentsOfPublicMethods")]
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
        /// <param name="e">ChildChangedEventArgs object.</param>
        /// <remarks>
        /// <para>Runs for every change below the object: an item's property, a list's add, remove, replace or reset,
        /// a grandchild's change; several times per keystroke in a deep graph. An override is cheap and idempotent:
        /// it recalculates what depends on the children, raises a change only for a value that changed (compare
        /// first, e.g. a cached total), and calls the base method, which passes the change on to the parent.</para>
        /// <para>A child's state announcements (WPF: IsDirty, IsValid, IsSavable, HasWarnings) do not come here: the
        /// object announces its own state.</para>
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected virtual void OnChildChanged(ChildChangedEventArgs e)
        {
            _childChangedHandlers?.Invoke(this, e);
        }

        /// <summary>
        /// Bubbles up child change events. Override it to handle child changes.
        /// Call base at first, if you want to bubble events before your code executes and vice versa.
        /// </summary>
        /// <param name="fieldName">a name of the field (or property) that has changed</param>
        /// <param name="sender">a (child) object that raised the event</param>
        /// <param name="e">change event arguments</param>
        /// <remarks>An item added to or removed from a child list re-checks the rules of the list property (e.g.
        /// <see cref="Rules.DataAnnotations.CommonRules.ItemCountAttribute"/>).</remarks>
        internal virtual void ChildHasChanged(string fieldName, object sender, ChildChangedEventArgs e)
        {
            // the child has changed already: its state before is the one announced last (if any)
            BeginStateChange(false);
            try
            {
                if (IsOwnListStructureChange(sender, e)) RecheckChildListRules(fieldName);

                // an item's own change comes as ChildChanged too (ItemChanged would repeat it); a list's
                // replacement of an item comes as ChildChanged with CollectionChanged Replace
                if (null == e.ListChangedArgs || e.ListChangedArgs.ListChangedType != ListChangedType.ItemChanged)
                    OnChildChanged(e);
            }
            finally
            {
                EndStateChange();
            }
        }

        // the list itself raised it (not an item, nor a grandchild bubbling up), and it gained or lost items
        private static bool IsOwnListStructureChange(object sender, ChildChangedEventArgs e)
        {
            if (null == sender || !ReferenceEquals(sender, e.ChildObject)) return false;

            if (null != e.ListChangedArgs)
            {
                var type = e.ListChangedArgs.ListChangedType;
                return type == ListChangedType.ItemAdded || type == ListChangedType.ItemDeleted
                    || type == ListChangedType.Reset;
            }

            if (null != e.CollectionChangedArgs)
                return e.CollectionChangedArgs.Action != NotifyCollectionChangedAction.Move;

            return false;
        }

        // the list property itself is not announced: a bound list control would only rebind the same list
        private void RecheckChildListRules(string propertyName)
        {
            if (_suspendValidation > 0 || propertyName.IsNullOrWhiteSpace()) return;

            var affected = RulesManager.CheckPropertyRules(propertyName);
            affected.Remove(propertyName);
            if (affected.Count > 0) OnPropertiesChanged(affected.ToArray());
        }

        #endregion

        #region State notification (WPF)

        [Flags]
        private enum TrackedState
        {
            None = 0,
            Dirty = 1,
            Valid = 2,
            Savable = 4,
            Warnings = 8,
            All = Dirty | Valid | Savable | Warnings
        }

        // the state properties as the bindings know them: announced last, or refreshed by a whole object notification;
        // null when unknown (WinForms mode, no handler, or a binding mode change)
        private TrackedState? _announcedState;
        // the depth of the state changes in progress, and the state before the outermost one
        private int _stateChangeDepth;
        private TrackedState? _stateBefore;

        // whether the state properties are announced: WPF bindings that some handler listens to
        private bool TracksState
            => BindingMode == BindingMode.Wpf && HasPropertyChangedHandlers;

        private TrackedState CaptureState()
        {
            var state = TrackedState.None;
            if (IsDirty) state |= TrackedState.Dirty;
            if (IsValid) state |= TrackedState.Valid;
            if (IsSavable) state |= TrackedState.Savable;
            if (HasWarnings) state |= TrackedState.Warnings;
            return state;
        }

        // begins a change that may change the state properties; the outermost one notes the state before it, which is
        // the one announced last or, for a change of the object itself (captureIfUnknown), the current one
        private void BeginStateChange(bool captureIfUnknown)
        {
            if (_stateChangeDepth > 0)
            {
                _stateChangeDepth++;
                return;
            }

            // captured before the depth is counted: a state property that throws (an app override) leaves no change
            // open, which would never be announced again
            var before = TracksState
                ? _announcedState ?? (captureIfUnknown ? CaptureState() : (TrackedState?)null)
                : null;
            _stateBefore = before;
            _stateChangeDepth = 1;
        }

        // ends a change; the outermost one announces the state properties that changed (all of them when the state
        // before is unknown)
        private void EndStateChange()
        {
            if (--_stateChangeDepth > 0) return;

            var before = _stateBefore;
            _stateBefore = null;

            if (!TracksState)
            {
                _announcedState = null;
                return;
            }
            // not announced: the bindings still show the state announced last
            if (!NotifyPropertyChangedEnabled || BindingsSuspended) return;

            var now = CaptureState();
            _announcedState = now;

            var changed = before.HasValue ? before.Value ^ now : TrackedState.All;
            if (changed == TrackedState.None) return;

            var names = new List<string>(4);
            if ((changed & TrackedState.Dirty) != 0) names.Add(nameof(IsDirty));
            if ((changed & TrackedState.Valid) != 0) names.Add(nameof(IsValid));
            if ((changed & TrackedState.Savable) != 0) names.Add(nameof(IsSavable));
            if ((changed & TrackedState.Warnings) != 0) names.Add(nameof(HasWarnings));
            OnPropertiesChanged(names.ToArray());
        }

        /// <inheritdoc />
        /// <remarks>Every binding refreshes on it, the state properties' included.</remarks>
        protected override void OnUnknownPropertyChanged()
        {
            base.OnUnknownPropertyChanged();

            // the bindings read the state now (if anything was raised)
            if (TracksState && NotifyPropertyChangedEnabled && !BindingsSuspended) _announcedState = CaptureState();
        }

        #endregion

        #endregion

        #region Equality

        /// <summary>
        /// Gets whether the object is this very instance: a domain object is equal to itself only.
        /// </summary>
        /// <param name="obj">the object to compare with</param>
        /// <returns>true if <paramref name="obj"/> is this instance, otherwise false</returns>
        /// <remarks>Sealed: lists (BindingList, <see cref="DomainBindingList{TChild}"/>) find their children by
        /// Equals (Remove, IndexOf, Contains), so an equality by value (e.g. by Id) would remove, move or commit
        /// another child (two new entities have no Id). Compare entities by their Id instead.</remarks>
        public sealed override bool Equals(object obj) => ReferenceEquals(this, obj);

        /// <summary>
        /// Gets the hash code of this very instance (see <see cref="Equals(object)"/>).
        /// </summary>
        /// <returns>the instance's hash code</returns>
        public sealed override int GetHashCode() => RuntimeHelpers.GetHashCode(this);

        #endregion

        #region Property Setters

        /// <summary>
        /// Checks the name of the property a value setter is invoked for: a property of this object's type.
        /// </summary>
        /// <param name="propertyName">the name to check</param>
        /// <returns>the name checked</returns>
        /// <exception cref="ArgumentNullException">the name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name</exception>
        /// <remarks>For an app defined value setter. The framework's value setters check the name when the value
        /// changes (in <see cref="ApplyValue{TValue}"/>): a method that calls a setter without the name fails on the
        /// first real change, not before.</remarks>
        protected string EnsurePropertyName(string propertyName)
        {
            if (propertyName.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(propertyName));

            if (!RulesManager.Metadata.HasProperty(propertyName)) throw new InvalidOperationException(
                $"Type {GetType().FullName} has no property {propertyName}: a value setter called from a method (rather " +
                "than from the property's setter) is given the property's name, e.g. propertyName: nameof(Status).");

            return propertyName;
        }

        /// <summary>
        /// Applies a changed value: unless the property is locked, raises PropertyChanging, assigns the field, marks the
        /// object dirty and invokes the post processing (or <see cref="PropertyHasChanged"/>).
        /// </summary>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name; or the value is a child
        /// (a domain object or a list of them: <see cref="SetChildPropertyValue{TValue}"/>)</exception>
        /// <remarks>Low level, for an app defined value setter (a type the framework has no setter for): it does no
        /// equality check, so every call is a change, and the app setter compares the values first. Not for a child
        /// (<see cref="SetChildPropertyValue{TValue}"/>), which it would not hook, nor a lookup
        /// (<see cref="SetLookupPropertyValue{TValue, TRefValue}"/>), which is compared by its identity.</remarks>
        protected bool ApplyValue<TValue>(string propertyName, ref TValue field, TValue value, Action postProcessing)
        {
            propertyName = EnsurePropertyName(propertyName);
            if (value is ITrackState) throw new InvalidOperationException(
                $"Property {propertyName} is set to a stateful object ({value.GetType().FullName}), which is a " +
                "child: set it by SetChildPropertyValue, its field marked [ChildField].");

            if (!CanWriteProperty(propertyName))
            {
                // notify UI to update value back to the old one
                OnPropertiesChanged(propertyName);
                return false;
            }

            OnPropertyChanging(propertyName);
            field = value;

            BeginStateChange(true);
            try
            {
                // dirty whatever the post processing does: a change is never lost for want of a PropertyHasChanged
                MarkDirty(true);
                if (null != postProcessing) postProcessing();
                else PropertyHasChanged(propertyName);
            }
            finally
            {
                EndStateChange();
            }

            return true;
        }


        /// <summary>
        /// Property setter that shall be used to set child object properties of the following types:
        /// 1. BindableBase;
        /// 2. ITrackState;
        /// 3. Any other class type if its state should be tracked by hooking into its events and
        /// it implements INotifyPropertyChanging, NotifyPropertyChanged, IBindingList or INotifyCollectionChanged.
        /// The field is the one marked [ChildField] for the property.
        /// </summary>
        /// <typeparam name="TValue">type of the child object</typeparam>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, no [ChildField] for it, or
        /// the field passed is not the one marked [ChildField] for it; or the child belongs to another object, is
        /// deleted, or is held by another child field</exception>
        /// <remarks>Does the following:
        /// 1. Checks if the new and old values are not the same instance (if so, returns false);
        /// 2. Checks if the property is not locked due to the entity state (if so, raises binding event and returns false);
        /// 3. Raises OnPropertyChanging (i.e. binding event);
        /// 4. Unhooks the old child;
        /// 5. Updates property value to the new one;
        /// 6. Hooks the new child (sets its parent, binding options and event handlers);
        /// 7. Marks the object dirty and invokes post processing action or, if it's null, PropertyHasChanged
        /// (i.e. checks rules and raises binding event).
        /// <para>The old child is detached, not deleted: unlike a list, a child field keeps no deleted children. A
        /// stored child is edited in place; if the app replaces it, the repository deletes the former child (e.g. by
        /// the parent's key).</para></remarks>
        protected bool SetChildPropertyValue<TValue>(ref TValue field, TValue newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
            where TValue : class
        {
            propertyName = EnsurePropertyName(propertyName);
            _childrenManager.EnsureFieldFor(propertyName, field);

            if (ReferenceEquals(field, newValue)) return false;

            _childrenManager.EnsureFree(propertyName, newValue);

            if (!CanWriteProperty(propertyName))
            {
                // notify UI to update value back to the old one
                OnPropertiesChanged(propertyName);
                return false;
            }

            OnPropertyChanging(propertyName);

            BeginStateChange(true);
            try
            {
                _childrenManager.UnregisterChildValueFor(propertyName);
                field = newValue;
                _childrenManager.RegisterChildValueFor(propertyName);

                MarkDirty(true);
                if (null != postProcessing) postProcessing();
                else PropertyHasChanged(propertyName);
            }
            finally
            {
                EndStateChange();
            }

            return true;
        }

        /// <summary>
        /// Property setter that shall be used to set ILookup properties.
        /// </summary>
        /// <typeparam name="TValue">type of the ILookup implementation</typeparam>
        /// <typeparam name="TRefValue">type of the domain entity the lookup references</typeparam>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name</exception>
        /// <remarks>
        /// <para>Lookups are compared by the entity referenced (<see cref="ILookup{T}.Id"/>), not by instance: an equal
        /// lookup fetched again is no change.</para>
        /// <para>A lookup coming with untrusted data (a client's DTO, an import) is only a claimed reference: its
        /// display data is the sender's, and the entity referenced may not exist, belong to another tenant or not be
        /// accessible to the user. A merge resolves it again from the server's lookups (or cache) by its identity and
        /// sets that instance; a repository checks the reference (a foreign key within the tenant).</para>
        /// </remarks>
        protected bool SetLookupPropertyValue<TValue, TRefValue>(ref TValue field, TValue newValue,
            Action postProcessing = null, [CallerMemberName] string propertyName = null)
            where TValue : ILookup<TRefValue>
        {
            // by the entity referenced, not by instance: an equal lookup fetched again is no change
            if (((ILookup<TRefValue>)field)?.Id == ((ILookup<TRefValue>)newValue)?.Id) return false;
            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set the identity of a referenced entity (a reference by its key, e.g.
        /// <c>DomainEntityIdentity&lt;Customer&gt; CustomerId</c>): compared by value.
        /// </summary>
        /// <typeparam name="TRef">type of the domain entity referenced</typeparam>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>
        /// <para>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a setter
        /// does and the conventions of its use.</para>
        /// <para>Identities are compared by value, not by instance: an equal identity (another instance, e.g. from a
        /// DTO, or a key differing in case only) is no change, and the stored instance is kept.</para>
        /// <para>An identity coming with untrusted data is only a claimed reference (see
        /// <see cref="DomainEntityIdentity{T}"/>).</para>
        /// </remarks>
        protected bool SetPropertyValue<TRef>(ref DomainEntityIdentity<TRef> field, DomainEntityIdentity<TRef> newValue,
            Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            // by value: an equal identity is no change
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set string properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="ignoreCase">whether to ignore case when evaluating (but NOT setting) value</param>
        /// <param name="trimValue">whether to trim values when evaluating and setting value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>
        /// <para>Every value setter does the following:</para>
        /// <list type="number">
        /// <item>checks the property's name (a property of this type);</item>
        /// <item>checks if the new and old values are the same, as stored (trimmed, rounded, without time etc.): if so,
        /// returns false;</item>
        /// <item>checks if the property is not locked due to the entity state (<see cref="CanWriteProperty"/>): if it is,
        /// raises a binding event (for the UI to show the old value back) and returns false, without an error;</item>
        /// <item>raises OnPropertyChanging (i.e. binding event);</item>
        /// <item>updates the field to the new value (as stored);</item>
        /// <item>marks the object dirty, and invokes the post processing action or, if it's null,
        /// <see cref="PropertyHasChanged"/> (i.e. checks rules and raises binding event).</item>
        /// </list>
        /// <para>Conventions of their use (see also the class remarks):</para>
        /// <list type="bullet">
        /// <item>A property's state changes only through its setter: never assign a property's backing field outside a
        /// constructor, or a cached calculated field's own recalculation method, which assigns it and raises
        /// <see cref="PropertyHasChanged"/> itself if the value has changed.</item>
        /// <item>Called from the property's setter, the compiler gives the property's name. Called from a method (a state
        /// change like <c>Post()</c>), the name is passed: <c>propertyName: nameof(Status)</c>; a wrong (or missing) name
        /// throws when the value changes, not before.</item>
        /// <item>A post processing action checks the property's rules and notifies: it calls
        /// <see cref="PropertyHasChanged"/> or <see cref="PropertiesHaveChanged"/> (e.g. recalculates totals, then
        /// calls <see cref="PropertiesHaveChanged"/> for the property and every property affected). The setter calls
        /// neither when given one: an action that only recalculates leaves the property's rules unchecked and the
        /// change unannounced, silently. The object is marked dirty by the setter either way.</item>
        /// <item>A setter written by hand (for a type no value setter takes) goes through <see cref="ApplyValue{TValue}"/>
        /// after comparing the values, which checks <see cref="CanWriteProperty"/>, raises PropertyChanging, marks
        /// the object dirty and checks the rules. One that assigns the field and calls <see cref="PropertyHasChanged"/>
        /// itself must call <see cref="CanWriteProperty"/> first and refuse a locked property, or a merge of untrusted
        /// data changes a locked value through it.</item>
        /// <item>A locked property is refused quietly: a merge of untrusted data relies on it, so it never writes the
        /// field directly to "force" a value.</item>
        /// <item>A decimal or double setter's <c>digits</c> are the property's round order (its
        /// <see cref="Metadata.DataAnnotations.DataKindAttribute"/>), so that a value is compared and stored as it will be
        /// persisted.</item>
        /// <item>A <see cref="DateTime"/> setter keeps the date only unless told otherwise (<c>ignoreTime</c>); times are
        /// stored in one kind throughout (UTC recommended: the date of a UTC time may differ from the local one).</item>
        /// <item>An enum setter refuses a value its type does not define (for a [Flags] enum, any bit it does not
        /// define).</item>
        /// </list>
        /// </remarks>
        protected bool SetPropertyValue(ref string field, string newValue, bool ignoreCase = false,
            bool trimValue = true, Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            if (StringValuesEqual(field, newValue, ignoreCase, trimValue)) return false;

            var value = trimValue ? (newValue ?? string.Empty).Trim() : newValue ?? string.Empty;
            return ApplyValue(propertyName, ref field, value, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set string properties whose text is sanitized
        /// (<see cref="TextSanitizer"/>): names, addresses, comments and the like typed or imported by users.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="sanitizing">how the text is sanitized: <see cref="TextSanitizing.SingleLine"/> or
        /// <see cref="TextSanitizing.MultiLine"/>; <see cref="TextSanitizing.None"/> sets it as
        /// <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> does (trimmed)</param>
        /// <param name="ignoreCase">whether to ignore case when evaluating (but NOT setting) value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <exception cref="ArgumentOutOfRangeException">the sanitizing is not a value of
        /// <see cref="TextSanitizing"/></exception>
        /// <remarks>
        /// <para>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a setter
        /// does and the conventions of its use.</para>
        /// <para>Compared as stored: the new value sanitized against the stored one sanitized, so that a value that
        /// differs only by what sanitizing removes is no change, and a stored value (e.g. from a DTO) is not rewritten
        /// for it. A null is set as an empty string.</para>
        /// </remarks>
        protected bool SetPropertyValue(ref string field, string newValue, TextSanitizing sanitizing,
            bool ignoreCase = false, Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            if (sanitizing == TextSanitizing.None)
                return SetPropertyValue(ref field, newValue, ignoreCase, true, postProcessing, propertyName);

            var value = TextSanitizer.Sanitize(newValue, sanitizing);
            if (StringValuesEqual(TextSanitizer.Sanitize(field, sanitizing), value, ignoreCase, false)) return false;
            return ApplyValue(propertyName, ref field, value, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set char properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref char field, char newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable char properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref char? field, char? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set Guid properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref Guid field, Guid newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable Guid properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref Guid? field, Guid? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set int properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref int field, int newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable int properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref int? field, int? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set uint properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref uint field, uint newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable uint properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref uint? field, uint? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set short properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref short field, short newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable short properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref short? field, short? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set ushort properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref ushort field, ushort newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable ushort properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref ushort? field, ushort? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set byte properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref byte field, byte newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable byte properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref byte? field, byte? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set sbyte properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref sbyte field, sbyte newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable sbyte properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref sbyte? field, sbyte? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set long properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref long field, long newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable long properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref long? field, long? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set ulong properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref ulong field, ulong newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable ulong properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref ulong? field, ulong? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set decimal properties: compared and stored rounded.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="digits">the property's round order (decimal places), as its DataKind declares</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        /// <exception cref="ArgumentOutOfRangeException">the digits are not within 0 to 28</exception>
        protected virtual bool SetPropertyValue(ref decimal field, decimal newValue, int digits,
            Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            var value = newValue.AccountingRound(digits);
            if (field.AccountingRound(digits) == value) return false;

            return ApplyValue(propertyName, ref field, value, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable decimal properties: compared and stored rounded.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="digits">the property's round order (decimal places), as its DataKind declares</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        /// <exception cref="ArgumentOutOfRangeException">the digits are not within 0 to 28</exception>
        protected virtual bool SetPropertyValue(ref decimal? field, decimal? newValue, int digits,
            Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            var value = newValue?.AccountingRound(digits);
            if (field?.AccountingRound(digits) == value) return false;

            return ApplyValue(propertyName, ref field, value, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set double properties: compared and stored rounded.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="digits">the property's round order (decimal places), as its DataKind declares</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        /// <exception cref="ArgumentException">the new value is not a number (NaN or an infinity)</exception>
        /// <exception cref="ArgumentOutOfRangeException">the digits are not within 0 to 15</exception>
        protected virtual bool SetPropertyValue(ref double field, double newValue, int digits,
            Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            if (double.IsNaN(newValue) || double.IsInfinity(newValue)) throw new ArgumentException(
                $"Property {propertyName} cannot be set to {newValue}: not a number.", nameof(newValue));

            // compared as stored: rounded, so that a value rounding to the stored one is no change
            var value = newValue.AccountingRound(digits);
            // a stored NaN or infinity (e.g. from a DTO) is not rounded: any number replaces it
            if (!double.IsNaN(field) && !double.IsInfinity(field)
                && field.AccountingRound(digits).EqualsTo(value, digits)) return false;

            return ApplyValue(propertyName, ref field, value, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable double properties: compared and stored rounded.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="digits">the property's round order (decimal places), as its DataKind declares</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        /// <exception cref="ArgumentException">the new value is not a number (NaN or an infinity)</exception>
        /// <exception cref="ArgumentOutOfRangeException">the digits are not within 0 to 15</exception>
        protected virtual bool SetPropertyValue(ref double? field, double? newValue, int digits,
            Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            if (newValue.HasValue && (double.IsNaN(newValue.Value) || double.IsInfinity(newValue.Value)))
                throw new ArgumentException($"Property {propertyName} cannot be set to {newValue}: not a number.",
                    nameof(newValue));

            if (!field.HasValue && !newValue.HasValue) return false;

            // compared as stored: rounded, so that a value rounding to the stored one is no change
            var value = newValue?.AccountingRound(digits);
            // a stored NaN or infinity (e.g. from a DTO) is not rounded: any number (or null) replaces it
            if (field.HasValue && value.HasValue && !double.IsNaN(field.Value) && !double.IsInfinity(field.Value)
                && field.Value.AccountingRound(digits).EqualsTo(value.Value, digits)) return false;

            return ApplyValue(propertyName, ref field, value, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set float properties: compared and stored rounded.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="digits">the property's round order (decimal places), as its DataKind declares</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        /// <exception cref="ArgumentException">the new value is not a number (NaN or an infinity)</exception>
        /// <exception cref="ArgumentOutOfRangeException">the digits are not within 0 to 15</exception>
        protected virtual bool SetPropertyValue(ref float field, float newValue, int digits,
            Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            if (float.IsNaN(newValue) || float.IsInfinity(newValue)) throw new ArgumentException(
                $"Property {propertyName} cannot be set to {newValue}: not a number.", nameof(newValue));

            // compared as stored: rounded, so that a value rounding to the stored one is no change
            var value = RoundFloat(newValue, digits);
            // a stored NaN or infinity (e.g. from a DTO) is not rounded: any number replaces it
            if (!float.IsNaN(field) && !float.IsInfinity(field) && RoundFloat(field, digits) == value) return false;

            return ApplyValue(propertyName, ref field, value, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable float properties: compared and stored rounded.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="digits">the property's round order (decimal places), as its DataKind declares</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        /// <exception cref="ArgumentException">the new value is not a number (NaN or an infinity)</exception>
        /// <exception cref="ArgumentOutOfRangeException">the digits are not within 0 to 15</exception>
        protected virtual bool SetPropertyValue(ref float? field, float? newValue, int digits,
            Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            if (newValue.HasValue && (float.IsNaN(newValue.Value) || float.IsInfinity(newValue.Value)))
                throw new ArgumentException($"Property {propertyName} cannot be set to {newValue}: not a number.",
                    nameof(newValue));

            if (!field.HasValue && !newValue.HasValue) return false;

            // compared as stored: rounded, so that a value rounding to the stored one is no change
            var value = newValue.HasValue ? RoundFloat(newValue.Value, digits) : (float?)null;
            // a stored NaN or infinity (e.g. from a DTO) is not rounded: any number (or null) replaces it
            if (field.HasValue && value.HasValue && !float.IsNaN(field.Value) && !float.IsInfinity(field.Value)
                && RoundFloat(field.Value, digits) == value.Value) return false;

            return ApplyValue(propertyName, ref field, value, postProcessing);
        }

        // a float rounded as a double is (and back to a float, as stored)
        private static float RoundFloat(float value, int digits) => (float)((double)value).AccountingRound(digits);

        /// <summary>
        /// Property setter that shall be used to set DateTime properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="ignoreTime">whether to keep (and compare) the date only</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref DateTime field, DateTime newValue, bool ignoreTime = true,
            Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            var value = ignoreTime ? newValue.Date : newValue;
            if ((ignoreTime ? field.Date : field) == value) return false;

            return ApplyValue(propertyName, ref field, value, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable DateTime properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="ignoreTime">whether to keep (and compare) the date only</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref DateTime? field, DateTime? newValue, bool ignoreTime = true,
            Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            var value = ignoreTime ? newValue?.Date : newValue;
            if ((ignoreTime ? field?.Date : field) == value) return false;

            return ApplyValue(propertyName, ref field, value, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set DateTimeOffset properties: compared exactly, the offset included.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>
        /// <para>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a setter
        /// does and the conventions of its use.</para>
        /// <para>The same moment at another offset (10:00+02:00 over 08:00+00:00) is a change: the offset is stored,
        /// and shown (<see cref="DateTimeOffset.EqualsExact"/>).</para>
        /// </remarks>
        protected bool SetPropertyValue(ref DateTimeOffset field, DateTimeOffset newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field.EqualsExact(newValue)) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable DateTimeOffset properties: compared exactly, the offset
        /// included.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>
        /// <para>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a setter
        /// does and the conventions of its use.</para>
        /// <para>The same moment at another offset (10:00+02:00 over 08:00+00:00) is a change: the offset is stored,
        /// and shown (<see cref="DateTimeOffset.EqualsExact"/>).</para>
        /// </remarks>
        protected bool SetPropertyValue(ref DateTimeOffset? field, DateTimeOffset? newValue,
            Action postProcessing = null, [CallerMemberName] string propertyName = null)
        {
            if (field.HasValue == newValue.HasValue && (!field.HasValue || field.Value.EqualsExact(newValue.Value)))
                return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set TimeSpan properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref TimeSpan field, TimeSpan newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable TimeSpan properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref TimeSpan? field, TimeSpan? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set bool properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref bool field, bool newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable bool properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        protected bool SetPropertyValue(ref bool? field, bool? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
        {
            if (field == newValue) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set enum properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        /// <typeparam name="TEnum">the enum type</typeparam>
        /// <exception cref="InvalidOperationException">the type is not an enum</exception>
        /// <exception cref="ArgumentOutOfRangeException">the value is not one the enum defines (for a [Flags] enum, it
        /// has a bit the enum does not define)</exception>
        protected bool SetEnumPropertyValue<TEnum>(ref TEnum field, TEnum newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
            where TEnum : struct, IConvertible
        {
            if (!typeof(TEnum).IsEnum) throw new InvalidOperationException(
                $"Method SetEnumPropertyValue<TEnum> only supports enums while the type passed is {typeof(TEnum).FullName}.");
            if (!typeof(TEnum).GetEnumInfo().IsDefined(newValue)) throw new ArgumentOutOfRangeException(nameof(newValue),
                newValue, $"Property {propertyName} cannot be set to {newValue}: not a value of {typeof(TEnum).FullName}.");

            if (EqualityComparer<TEnum>.Default.Equals(newValue, field)) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set nullable enum properties.
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value; null for none</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a
        /// setter does and the conventions of its use.</remarks>
        /// <typeparam name="TEnum">the enum type</typeparam>
        /// <exception cref="InvalidOperationException">the type is not an enum</exception>
        /// <exception cref="ArgumentOutOfRangeException">the value is not null nor one the enum defines (for a [Flags]
        /// enum, it has a bit the enum does not define)</exception>
        protected bool SetEnumPropertyValue<TEnum>(ref TEnum? field, TEnum? newValue, Action postProcessing = null,
            [CallerMemberName] string propertyName = null)
            where TEnum : struct, IConvertible
        {
            if (!typeof(TEnum).IsEnum) throw new InvalidOperationException(
                $"Method SetEnumPropertyValue<TEnum> only supports enums while the type passed is {typeof(TEnum).FullName}.");
            if (newValue.HasValue && !typeof(TEnum).GetEnumInfo().IsDefined(newValue.Value))
                throw new ArgumentOutOfRangeException(nameof(newValue), newValue.Value, $"Property {propertyName} " +
                    $"cannot be set to {newValue.Value}: not a value of {typeof(TEnum).FullName}.");

            if (Nullable.Equals(newValue, field)) return false;

            return ApplyValue(propertyName, ref field, newValue, postProcessing);
        }

        /// <summary>
        /// Property setter that shall be used to set object properties, e.g. for <see cref="Files.FileContent"/>; not
        /// for a child (<see cref="SetChildPropertyValue{TValue}"/>), a lookup
        /// (<see cref="SetLookupPropertyValue{TValue, TRefValue}"/>) nor an identity
        /// (<see cref="SetPropertyValue{TRef}(ref DomainEntityIdentity{TRef}, DomainEntityIdentity{TRef}, Action, string)"/>,
        /// which compares by value). Compared by instance.
        /// A disposable old value is not disposed by default (see <paramref name="disposeOld"/>).
        /// </summary>
        /// <param name="field">the property's backing field (passed by ref; assigned on a change)</param>
        /// <param name="newValue">the new value</param>
        /// <param name="disposeOld">whether to dispose old value (if its not null and IDisposable); only for a value the
        /// object owns: a DTO made by ToDto shares the instance (it is not copied), and so does whoever still holds it,
        /// whose value is disposed too</param>
        /// <param name="postProcessing">an action invoked after the value is set, in place of
        /// <see cref="PropertyHasChanged"/>: it checks the rules and notifies (<see cref="PropertyHasChanged"/>,
        /// <see cref="PropertiesHaveChanged"/>, <see cref="CheckPropertyRules"/>); null for
        /// <see cref="PropertyHasChanged"/></param>
        /// <param name="propertyName">the property's name: given by the compiler when called from the property's
        /// setter; passed by name when called from a method (<c>propertyName: nameof(Status)</c>)</param>
        /// <returns>true if the value has changed, otherwise false</returns>
        /// <exception cref="ArgumentNullException">the property name is null or empty</exception>
        /// <exception cref="InvalidOperationException">the type has no property of that name, e.g. the setter is called
        /// from a method without passing the name</exception>
        /// <remarks>
        /// <para>See <see cref="SetPropertyValue(ref string, string, bool, bool, Action, string)"/> for what a setter
        /// does and the conventions of its use.</para>
        /// <para>A <see cref="Files.FileContent"/> property is an upload (see the remarks of
        /// <see cref="Files.FileContent"/>): null means nothing uploaded, never a deletion.</para>
        /// </remarks>
        /// <typeparam name="TValue">the object type</typeparam>
        /// <exception cref="InvalidOperationException">the object is stateful (a domain object or a list of them),
        /// which is a child (<see cref="SetChildPropertyValue{TValue}"/>); or a lookup
        /// (<see cref="SetLookupPropertyValue{TValue, TRefValue}"/>)</exception>
        protected bool SetObjectPropertyValue<TValue>(ref TValue field, TValue newValue,
            bool disposeOld = false, Action postProcessing = null, [CallerMemberName] string propertyName = null)
            where TValue : class
        {
            if (newValue is ITrackState) throw new InvalidOperationException(
                $"Property {propertyName} is set to a stateful object ({newValue.GetType().FullName}), which is a " +
                "child: set it by SetChildPropertyValue, its field marked [ChildField].");
            if (null != newValue && newValue.GetType().IsLookup()) throw new InvalidOperationException(
                $"Property {propertyName} is set to a lookup ({newValue.GetType().FullName}): set it by " +
                "SetLookupPropertyValue, which compares lookups by the entity they reference.");

            propertyName = EnsurePropertyName(propertyName);

            if (null == field && null == newValue) return false;
            if (null != field && null != newValue && ReferenceEquals(field, newValue)) return false;

            if (!CanWriteProperty(propertyName))
            {
                // notify UI to update value back to the old one
                OnPropertiesChanged(propertyName);
                return false;
            }

            OnPropertyChanging(propertyName);

            if (disposeOld && null != field && field is IDisposable disposable)
                disposable.Dispose();

            field = newValue;

            BeginStateChange(true);
            try
            {
                MarkDirty(true);
                if (null != postProcessing) postProcessing();
                else PropertyHasChanged(propertyName);
            }
            finally
            {
                EndStateChange();
            }

            return true;
        }


        private bool StringValuesEqual(string oldValue, string newValue, bool ignoreCase = false, bool trimValue = true)
        {
            var first = oldValue ?? string.Empty;
            var second = newValue ?? string.Empty;
            if (trimValue)
            {
                first = first.Trim();
                second = second.Trim();
            }

            return ignoreCase
                ? first.Equals(second, StringComparison.CurrentCultureIgnoreCase)
                : first.Equals(second, StringComparison.Ordinal);
        }

        #endregion

        /// <summary>
        /// apply with using pattern to temporally disable validation
        /// </summary>
        private sealed class SuspendValidationInt<TC> : IDisposable where TC : DomainObject<T>
        {
            private readonly TC _entity;
            private bool disposedValue;

            /// <summary>
            /// apply with using pattern to temporally disable validation
            /// </summary>
            /// <param name="entity">a domain object to temporally disable validation for</param>
            public SuspendValidationInt(TC entity)
            {
                _entity = entity ?? throw new ArgumentNullException(nameof(entity));
                _entity._suspendValidation += 1;
            }

            private void Dispose(bool disposing)
            {
                if (!disposedValue)
                {
                    if (disposing && _entity._suspendValidation > 0)
                    {
                        _entity._suspendValidation -= 1;
                    }

                    disposedValue = true;
                }
            }

            void IDisposable.Dispose()
            {
                // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
                Dispose(disposing: true);
            }
        }
    }
}
