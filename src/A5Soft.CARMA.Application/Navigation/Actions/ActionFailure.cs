namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Why an action failed (<see cref="ActionOutcome"/>).
    /// </summary>
    public enum ActionFailure
    {
        /// <summary>It did not fail.</summary>
        None,

        /// <summary>A business rule refused it (including authorization and a service being unavailable): the GUI shows
        /// <see cref="ActionOutcome.Message"/>, the app's localized text.</summary>
        Business,

        /// <summary>The user is no longer authenticated: the GUI asks the user to log in again.</summary>
        NotAuthenticated,

        /// <summary>A bug: an error that is neither a cancellation, a business failure nor a lost authentication. It is
        /// logged once under <see cref="ActionOutcome.CorrelationId"/>; <see cref="ActionOutcome.Message"/> is the app's
        /// text for it (<see cref="IExceptionFactory.InternalError"/>).</summary>
        InternalError
    }
}
