using A5Soft.CARMA.Domain;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Runs an action (<see cref="ActionItem"/>): for a page or dialog, makes the navigation request; otherwise invokes
    /// the use case, catches its failure, and tells the scope's views about the entity changes
    /// (<see cref="IChangeHub"/>). The GUI only turns each <see cref="ActionOutcome"/> into visuals.
    /// </summary>
    /// <remarks>The GUI asks <see cref="ActionItem.ConfirmationQuestion"/> first, if any.</remarks>
    [Service(ServiceLifetime.Scoped)]
    public interface IActionExecutor
    {
        /// <summary>
        /// Runs an action on a single target, a list, or a selection at once (a dedicated bulk use case).
        /// </summary>
        /// <param name="action">the action, from the <see cref="IActionProvider"/> of the same scope</param>
        /// <param name="origin">the form running it, which applies the outcome itself and skips its own entity change
        /// (<see cref="EntityChange.Origin"/>); null for none</param>
        /// <param name="cancellationToken">a token to cancel the use case, where it can be (a read only one)</param>
        /// <returns>the outcome; a failure is an outcome, not an exception</returns>
        /// <exception cref="InvalidOperationException">the action is disabled, or it is repeated per row (run it with
        /// <see cref="ExecuteEachAsync"/>)</exception>
        Task<ActionOutcome> ExecuteAsync(ActionItem action, object origin = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Runs any action, yielding an outcome as each item finishes: one per selected row, in order, for an action
        /// repeated per row (<see cref="ActionItem.IsRepeated"/>); the single outcome for any other.
        /// </summary>
        /// <remarks>
        /// <para>The rows run one at a time, each its own use case call (and transaction); its entity change is published
        /// before the next row runs, so every view updates as the sequence progresses.</para>
        /// <para>A failed row does not stop the sequence. It ends after a transient failure
        /// (<see cref="ActionOutcome.IsTransient"/>), a lost authentication or a cancellation during a row (that row's
        /// outcome yielded first), and when cancelled between rows.</para>
        /// </remarks>
        /// <param name="action">the action, from the <see cref="IActionProvider"/> of the same scope</param>
        /// <param name="origin">as for <see cref="ExecuteAsync"/></param>
        /// <param name="cancellationToken">a token to stop the sequence, and to cancel a use case where it can be</param>
        /// <exception cref="InvalidOperationException">the action is disabled</exception>
        IAsyncEnumerable<ActionOutcome> ExecuteEachAsync(ActionItem action, object origin = null,
            CancellationToken cancellationToken = default);
    }
}
