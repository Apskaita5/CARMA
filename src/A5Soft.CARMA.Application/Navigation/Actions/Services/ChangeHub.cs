using A5Soft.CARMA.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace A5Soft.CARMA.Application.Navigation.Actions.Services
{
    /// <summary>
    /// The framework's <see cref="IChangeHub"/>. Thread safe.
    /// </summary>
    [DefaultServiceImplementation(typeof(IChangeHub))]
    public sealed class ChangeHub : IChangeHub
    {
        private readonly object _lock = new object();
        private List<Subscription> _subscriptions = new List<Subscription>();


        /// <inheritdoc />
        public void Publish(EntityChange change)
        {
            if (null == change) throw new ArgumentNullException(nameof(change));

            List<Subscription> subscriptions;
            lock (_lock) subscriptions = _subscriptions;   // replaced, never changed: a snapshot

            List<Exception> errors = null;
            foreach (var subscription in subscriptions.Where(s => s.Wants(change)))
            {
                try
                {
                    subscription.Handler(change);
                }
                catch (Exception ex)
                {
                    (errors ?? (errors = new List<Exception>())).Add(ex);
                }
            }

            if (null != errors) throw new AggregateException($"Handlers of the change {change} failed.", errors);
        }

        /// <inheritdoc />
        public IDisposable Subscribe(Action<EntityChange> handler) => Add(handler, null);

        /// <inheritdoc />
        public IDisposable Subscribe(Action<EntityChange> handler, params Type[] entityTypes)
        {
            if (null == entityTypes || entityTypes.Length < 1 || entityTypes.Any(t => null == t))
                throw new ArgumentException("Give at least one entity type, and no null.", nameof(entityTypes));
            return Add(handler, new HashSet<Type>(entityTypes));
        }


        private IDisposable Add(Action<EntityChange> handler, HashSet<Type> entityTypes)
        {
            var subscription = new Subscription(this, handler ?? throw new ArgumentNullException(nameof(handler)),
                entityTypes);
            lock (_lock) _subscriptions = new List<Subscription>(_subscriptions) { subscription };
            return subscription;
        }

        private void Remove(Subscription subscription)
        {
            lock (_lock) _subscriptions = _subscriptions.Where(s => s != subscription).ToList();
        }


        private sealed class Subscription : IDisposable
        {
            private ChangeHub _hub;

            internal Subscription(ChangeHub hub, Action<EntityChange> handler, HashSet<Type> entityTypes)
            {
                _hub = hub;
                Handler = handler;
                EntityTypes = entityTypes;
            }

            internal Action<EntityChange> Handler { get; }

            private HashSet<Type> EntityTypes { get; }

            internal bool Wants(EntityChange change) => null == EntityTypes || EntityTypes.Contains(change.EntityType);

            public void Dispose() => Interlocked.Exchange(ref _hub, null)?.Remove(this);
        }
    }
}
