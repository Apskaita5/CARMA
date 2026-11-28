namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// How an action, or one item of an action repeated over a selection, ended (<see cref="ActionOutcome"/>).
    /// </summary>
    public enum ActionStatus
    {
        /// <summary>The action succeeded.</summary>
        Succeeded,

        /// <summary>The action failed: see <see cref="ActionOutcome.Failure"/>.</summary>
        Failed,

        /// <summary>The action was cancelled through its cancellation token.</summary>
        Cancelled
    }
}
