using A5Soft.CARMA.Domain;
using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Gives the actions the GUI shows, bound to their target, for the scope: only those whose use case the scope's
    /// identity may invoke (tenant-scoped ones only within a tenant), of the app and of the plugins that apply to the
    /// scope, and, for a page or dialog, only where the use case has a form (<see cref="IFormResolver"/>). Actions whose
    /// conditions do not hold are given disabled.
    /// </summary>
    /// <remarks>On the first call, every action requiring confirmation is checked against the use case metadata (a
    /// confirmation question; a bulk confirmation question when a list repeats it); a missing question throws on every
    /// call until fixed.</remarks>
    [Service(ServiceLifetime.Scoped)]
    public interface IActionProvider
    {
        /// <summary>
        /// Gets the actions on a loaded entity or a details view of it, e.g. the buttons of its form or view.
        /// </summary>
        /// <param name="target">the entity (<see cref="IDomainEntity{T}"/>) or the details view
        /// (<see cref="EntityQueryResultBase{T}"/>)</param>
        /// <param name="currentUseCase">the use case of the form or view showing it, left out; null for none</param>
        /// <returns>the actions; none for a new entity, which has no identity yet</returns>
        /// <exception cref="ArgumentException">the object is neither a domain entity nor a details view</exception>
        /// <exception cref="InvalidOperationException">the target's type does not override <c>ToString()</c>, or the
        /// metadata check fails</exception>
        IReadOnlyList<ActionItem> ForReference(object target, Type currentUseCase = null);

        /// <summary>
        /// Gets the actions of a row, e.g. for its context menu: its entity's actions, then the actions of each entity
        /// it offers (<see cref="ActionItem.Group"/>), then its own (<see cref="RowActions{TRow}"/>).
        /// </summary>
        /// <param name="row">the row</param>
        /// <exception cref="InvalidOperationException">the row's type does not override <c>ToString()</c>, or the
        /// metadata check fails</exception>
        IReadOnlyList<ActionItem> ForRow(object row);

        /// <summary>
        /// Gets the actions of a list, e.g. its buttons: the ones without rows, and those on the selected rows (a
        /// dedicated bulk use case, or an action repeated per row).
        /// </summary>
        /// <param name="queryUseCaseType">the query use case whose result the list shows</param>
        /// <param name="selection">the selected rows; null for none</param>
        /// <exception cref="ArgumentException">a selected row is not of the list's row type</exception>
        /// <exception cref="InvalidOperationException">the metadata check fails</exception>
        IReadOnlyList<ActionItem> ForList(Type queryUseCaseType, IReadOnlyList<object> selection = null);
    }
}
