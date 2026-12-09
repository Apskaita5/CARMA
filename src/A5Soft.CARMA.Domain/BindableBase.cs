using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using System;
using System.ComponentModel;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// This class implements INotifyPropertyChanged and INotifyPropertyChanging. A domain object is never serialized:
    /// its state crosses a boundary as its DTO.
    /// </summary>
    public abstract class BindableBase : INotifyPropertyChanged, INotifyPropertyChanging, IDomainObject, IBindable
    {
        /// <summary>
        /// Creates an instance of the object.
        /// </summary>
        protected BindableBase() { }


        private bool _notifyPropertyChangedEnabled = false;
        private bool _notifyPropertyChangingEnabled = false;
        private BindingMode _bindingMode = BindingMode.WinForms;
        private int _suspendBinding = 0;


        /// <inheritdoc cref="IBindable.NotifyPropertyChangedEnabled" />
        /// <remarks>Off by default: a root object raises no PropertyChanged until the UI binding it turns it on (a
        /// child is turned on by its parent); server side code needs none.</remarks>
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
                    OnNotifyPropertyChangedEnabledChanged();
                }
            }
        }

        /// <inheritdoc cref="IBindable.NotifyPropertyChangingEnabled" />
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
                    OnNotifyPropertyChangingEnabledChanged();
                }
            }
        }

        /// <inheritdoc cref="IBindable.BindingMode" />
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
                    OnBindingModeChanged();
                }
            }
        }


        /// <summary>
        /// Override this method to update child objects bindings.
        /// </summary>
        protected virtual void OnNotifyPropertyChangedEnabledChanged() { }

        /// <summary>
        /// Override this method to update child objects bindings.
        /// </summary>
        protected virtual void OnNotifyPropertyChangingEnabledChanged() { }

        /// <summary>
        /// Override this method to update child objects bindings.
        /// </summary>
        protected virtual void OnBindingModeChanged() { }

        /// <summary>
        /// apply with using pattern to temporally disable binding events
        /// </summary>
        /// <remarks>For domain code (e.g. a merge), not for the GUI level: no notification is raised when the
        /// suspension ends, so code that uses it on an object bound to a GUI refreshes the GUI afterwards.</remarks>
        public IDisposable SuspendBindings()
            => new SuspendBindingsInt(this);

        /// <summary>
        /// Gets whether binding events are suspended (<see cref="SuspendBindings"/>): no PropertyChanged nor
        /// PropertyChanging is raised.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected bool BindingsSuspended
            => _suspendBinding > 0;

        #region INotifyPropertyChanged

        /// <inheritdoc cref="INotifyPropertyChanged.PropertyChanged" />
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>
        /// Gets whether any handler listens to <see cref="PropertyChanged"/>.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected bool HasPropertyChangedHandlers
            => null != PropertyChanged;

        /// <summary>
        /// Call this method to raise the PropertyChanged event for a specific property.
        /// </summary>
        /// <param name="propertyName">Name of the property that has changed.</param>
        /// <remarks>
        /// This method may be called by properties in the business  class to indicate the change in a specific property.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected virtual void OnPropertyChanged(string propertyName)
        {
            if (NotifyPropertyChangedEnabled && _suspendBinding < 1)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        /// <summary>
        /// Call this method to raise the PropertyChanged event for the properties specified.
        /// </summary>
        /// <param name="propertyNames">Names of the properties that has changed.</param>
        /// <remarks>
        /// This method may be called by methods in the business class to indicate the change in multiple properties.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected virtual void OnPropertiesChanged(params string[] propertyNames)
        {
            // no names: the whole object (rather than an index out of range in WinForms mode)
            if (null == propertyNames || propertyNames.Length < 1)
            {
                OnUnknownPropertyChanged();
                return;
            }

            if (NotifyPropertyChangedEnabled && _suspendBinding < 1)
            {
                if (_bindingMode == BindingMode.WinForms)
                {
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyNames[0]));
                }
                else
                {
                    foreach (var propertyName in propertyNames)
                    {
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
                    }
                }
            }
        }

        /// <summary>
        /// Call this method to raise the PropertyChanged event for all object properties.
        /// </summary>
        /// <remarks>
        /// This method is automatically called by MarkDirty. It actually raises PropertyChanged for an empty string,
        /// which tells data binding to refresh all properties.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected virtual void OnUnknownPropertyChanged()
        {
            OnPropertyChanged(string.Empty);
        }

        #endregion

        #region INotifyPropertyChanging

        /// <inheritdoc cref="INotifyPropertyChanging.PropertyChanging" />
        public event PropertyChangingEventHandler PropertyChanging;

        /// <summary>
        /// Call this method to raise the PropertyChanging event for all object properties.
        /// </summary>
        /// <remarks>
        /// This method is automatically called by MarkDirty. It actually raises PropertyChanging for an empty string,
        /// which tells data binding to refresh all properties.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected virtual void OnUnknownPropertyChanging()
        {
            OnPropertyChanging(string.Empty);
        }

        /// <summary>
        /// Call this method to raise the PropertyChanging event for a specific property.
        /// </summary>
        /// <param name="propertyName">Name of the property that has Changing.</param>
        /// <remarks>
        /// This method may be called by properties in the business class to indicate the change in a specific property.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected virtual void OnPropertyChanging(string propertyName)
        {
            if (NotifyPropertyChangingEnabled && _suspendBinding < 1)
            {
                PropertyChanging?.Invoke(this, new PropertyChangingEventArgs(propertyName));
            }
        }

        /// <summary>
        /// Call this method to raise the PropertyChanging event for the properties specified.
        /// </summary>
        /// <param name="propertyNames">Names of the properties that has Changing.</param>
        /// <remarks>
        /// This method may be called by methods in the business class to indicate the change in multiple properties.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        protected virtual void OnPropertiesChanging(params string[] propertyNames)
        {
            if (NotifyPropertyChangingEnabled && _suspendBinding < 1)
            {
                // no names: the whole object
                if (null == propertyNames || propertyNames.Length < 1)
                {
                    OnUnknownPropertyChanging();
                    return;
                }
                foreach (var propertyName in propertyNames)
                {
                    PropertyChanging?.Invoke(this, new PropertyChangingEventArgs(propertyName));
                }
            }
        }

        #endregion

        /// <summary>
        /// apply with using pattern to temporally disable binding events
        /// </summary>
        private sealed class SuspendBindingsInt : IDisposable
        {
            private bool disposedValue;
            private BindableBase _forDomainObject;

            /// <summary>
            /// apply with using pattern to temporally disable binding events 
            /// </summary>
            /// <param name="forDomainObject">a domain object to disable the binding events for</param>
            public SuspendBindingsInt(BindableBase forDomainObject)
            {
                _forDomainObject = forDomainObject ?? throw new ArgumentNullException(nameof(forDomainObject));
                forDomainObject._suspendBinding += 1;
            }

            private void Dispose(bool disposing)
            {
                if (!disposedValue)
                {
                    if (disposing && _forDomainObject._suspendBinding > 0)
                    {
                        _forDomainObject._suspendBinding -= 1;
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
