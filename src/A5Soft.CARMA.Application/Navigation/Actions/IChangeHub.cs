using A5Soft.CARMA.Domain;
using System;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Tells the scope's views (open lists and forms) about entity changes made in the scope, so that each updates
    /// itself: a list fetches again (<see cref="ActionCatalog.RefreshesList"/>) or replaces, removes or refreshes its
    /// rows (<see cref="ActionCatalog.GetRowChange"/>), a form or details view of the entity reloads or closes
    /// (<see cref="ActionCatalog.GetViewChange"/>). Only changes made by the current user in the scope: there is no
    /// server push.
    /// </summary>
    /// <remarks>
    /// <para>Scoped: a Blazor circuit, a WinForms, Avalonia or MAUI app's scope.</para>
    /// <para>Handlers run on the publisher's thread, in subscription order: a GUI handler marshals to its UI thread
    /// itself (e.g. <c>Control.BeginInvoke</c>, <c>ComponentBase.InvokeAsync</c>). Every handler runs even if one
    /// throws; the exceptions are thrown together afterwards as an <see cref="AggregateException"/>.</para>
    /// <para>Every list applies every change, the list an action ran from included: that is how an action's effects
    /// reach every row they concern, item by item for an action repeated over a selection. Only a form that published
    /// its own change skips it (<see cref="EntityChange.Origin"/>).</para>
    /// <para>A view disposes its subscription when it closes.</para>
    /// </remarks>
    [Service(ServiceLifetime.Scoped)]
    public interface IChangeHub
    {
        /// <summary>
        /// Tells every subscriber about a change.
        /// </summary>
        /// <param name="change">the change</param>
        /// <exception cref="AggregateException">a handler threw</exception>
        void Publish(EntityChange change);

        /// <summary>
        /// Subscribes to every change.
        /// </summary>
        /// <param name="handler">the handler</param>
        /// <returns>the subscription: dispose to end it</returns>
        IDisposable Subscribe(Action<EntityChange> handler);

        /// <summary>
        /// Subscribes to the changes of the entity types given.
        /// </summary>
        /// <param name="handler">the handler</param>
        /// <param name="entityTypes">the entity types, e.g. the ones a list's rows show or track</param>
        /// <returns>the subscription: dispose to end it</returns>
        IDisposable Subscribe(Action<EntityChange> handler, params Type[] entityTypes);
    }
}
