using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Domain.Files;
using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// How an action, or one item of an action repeated over a selection, ended and what the GUI does next
    /// (<see cref="IActionExecutor"/>): show the message, open the form, save the file, update its non-entity rows or
    /// its form. Entity rows, in every list, update through the <see cref="IChangeHub"/>.
    /// </summary>
    public sealed class ActionOutcome
    {
        private ActionOutcome() { }


        /// <summary>Gets how the action ended.</summary>
        public ActionStatus Status { get; private set; }

        /// <summary>Gets whether the action succeeded.</summary>
        public bool Succeeded => Status == ActionStatus.Succeeded;

        /// <summary>Gets why the action failed.</summary>
        public ActionFailure Failure { get; private set; }

        /// <summary>
        /// Gets the text to show: the use case's success message (<c>{0}</c> filled with the target's description, or for
        /// a dedicated bulk use case the number of rows), a business failure's message, or the app's text for an internal
        /// error (<see cref="IExceptionFactory.InternalError"/>); for an item of a repeated action, a failure's text is
        /// prefixed with the item's description ("{description}: {message}"). Null for none.
        /// </summary>
        public string Message { get; private set; }

        /// <summary>
        /// Gets the exception: of a failure, or of a view that failed to update after a success (logged already);
        /// null for none.
        /// </summary>
        public Exception Error { get; private set; }

        /// <summary>Gets the id an internal error is logged under, for the user to quote; null for other outcomes.</summary>
        public string CorrelationId { get; private set; }

        /// <summary>
        /// Gets whether the failure is transient (a service temporarily unavailable): a repeated action stops after it,
        /// as the rows not yet run would fail the same way; the GUI may offer to try again later.
        /// </summary>
        public bool IsTransient { get; private set; }

        /// <summary>Gets the target: the row (also the item of a repeated action), the loaded entity or the details view;
        /// null for a list action.</summary>
        public object Target { get; private set; }

        /// <summary>Gets the target's description; null for an action on a list or a selection.</summary>
        public string TargetDescription { get; private set; }

        /// <summary>Gets the use case result; null for none.</summary>
        public object Result { get; private set; }

        /// <summary>Gets what to open (Navigate, Dialog); null otherwise.</summary>
        public NavigationRequest Navigation { get; private set; }

        /// <summary>Gets the file to save or open (Download); the GUI disposes it.</summary>
        public FileContent File { get; private set; }

        /// <summary>
        /// Gets what the view that ran the action does with its rows without an entity: a row action's row, or the
        /// selected rows of a dedicated bulk action that are not an entity's. Entity rows update through the
        /// <see cref="IChangeHub"/> in every list, this one included.
        /// </summary>
        public IReadOnlyList<RowChange> RowChanges { get; private set; } = Array.Empty<RowChange>();

        /// <summary>Gets whether the list that ran the action fetches its rows again.</summary>
        public bool RefreshList { get; private set; }

        /// <summary>Gets whether the form or details view that ran the action reloads its entity.</summary>
        public bool RefreshTarget { get; private set; }

        /// <summary>Gets whether the entity the form or details view shows was deleted: the GUI closes it.</summary>
        public bool TargetRemoved { get; private set; }

        /// <summary>
        /// Gets whether the action has started or ended a session (entered or left a tenant, logged out): a scope's
        /// identity is set once, so the GUI starts a new scope, with <see cref="NewIdentity"/> if any (e.g. a Blazor
        /// app reloads, a WinForms app disposes the scope and creates a new one).
        /// </summary>
        public bool SessionChanged { get; private set; }

        /// <summary>Gets the identity of the new session (entering or leaving a tenant); null after logging out, and for
        /// other actions.</summary>
        public CarmaIdentity NewIdentity { get; private set; }


        internal static ActionOutcome Navigated(NavigationRequest request, object target, string description)
            => new ActionOutcome
            {
                Status = ActionStatus.Succeeded,
                Navigation = request,
                Target = target,
                TargetDescription = description
            };

        internal static ActionOutcome Done(object target, string description, object result, string message,
            IReadOnlyList<RowChange> rowChanges, bool refreshList, bool refreshTarget, bool targetRemoved)
            => new ActionOutcome
            {
                Status = ActionStatus.Succeeded,
                Target = target,
                TargetDescription = description,
                Result = result,
                File = result as FileContent,
                Message = message,
                RowChanges = rowChanges ?? Array.Empty<RowChange>(),
                RefreshList = refreshList,
                RefreshTarget = refreshTarget,
                TargetRemoved = targetRemoved
            };

        internal static ActionOutcome Failed(object target, string description, ActionFailure failure, Exception error,
            string message, string correlationId, bool isTransient)
            => new ActionOutcome
            {
                Status = ActionStatus.Failed,
                Target = target,
                TargetDescription = description,
                Failure = failure,
                Error = error,
                Message = message,
                CorrelationId = correlationId,
                IsTransient = isTransient
            };

        internal static ActionOutcome Cancelled(object target, string description, Exception error)
            => new ActionOutcome
            {
                Status = ActionStatus.Cancelled,
                Target = target,
                TargetDescription = description,
                Error = error
            };

        internal ActionOutcome WithSession(CarmaIdentity newIdentity)
        {
            SessionChanged = true;
            NewIdentity = newIdentity;
            return this;
        }

        internal ActionOutcome WithViewError(Exception error)
        {
            Error = error;
            return this;
        }
    }
}
