namespace A5Soft.CARMA.Application.Navigation
{
    /// <summary>
    /// How a form opens for a use case (<see cref="NavigationRequest"/>). Which form opens, an edit form or a details
    /// view, is the use case's: the mode only says how the same use case's form starts.
    /// </summary>
    public enum NavigationMode
    {
        /// <summary>Opens the use case's form for a new entity, with no reference (e.g. from the main menu or a list).</summary>
        New,

        /// <summary>Opens the referenced entity in the use case's form: for editing or for details, as the use case
        /// defines (an edit use case's form edits it, a details use case's view shows it).</summary>
        Edit,

        /// <summary>Opens the use case's form for a new entity copied from the referenced one.</summary>
        Copy,

        /// <summary>Opens the use case's form for a new entity created for the referenced one (its owner, e.g. an
        /// invoice for a client).</summary>
        CreateFor
    }
}
