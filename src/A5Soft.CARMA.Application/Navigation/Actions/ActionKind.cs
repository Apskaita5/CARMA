namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// What an action does.
    /// </summary>
    public enum ActionKind
    {
        /// <summary>Opens the use case's page or window (<see cref="IFormResolver"/>).</summary>
        Navigate,

        /// <summary>Opens the use case's dialog (<see cref="IFormResolver"/>, <c>dialog: true</c>).</summary>
        Dialog,

        /// <summary>Invokes the use case (<see cref="IActionExecutor"/>), without a form.</summary>
        Execute,

        /// <summary>Invokes the use case and gives its file (<see cref="Domain.Files.FileContent"/>) to the GUI; not
        /// repeated over a selection (several files would need packaging).</summary>
        Download
    }
}
