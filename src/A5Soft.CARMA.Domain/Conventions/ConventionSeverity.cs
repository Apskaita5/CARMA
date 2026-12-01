namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// How serious a convention violation is.
    /// </summary>
    public enum ConventionSeverity
    {
        /// <summary>A defect: fails a test (<see cref="ConventionReport.ThrowIfErrors"/>) and refuses a plugin.</summary>
        Error = 0,

        /// <summary>Worth fixing, but not a defect: reported, never failing a test or refusing a plugin.</summary>
        Warning = 1
    }
}
