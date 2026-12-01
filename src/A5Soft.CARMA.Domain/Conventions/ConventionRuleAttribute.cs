using System;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// Marks an app's or a plugin's own convention rule (<see cref="IConventionRule"/>) to be found and run without
    /// listing it in the options (<see cref="ConventionOptions.Rules"/>).
    /// </summary>
    /// <remarks>
    /// <para>Where a rule marked so runs:</para>
    /// <list type="bullet">
    /// <item>in unit tests, over the assemblies of a run that declare it (e.g. the app's assemblies checked together,
    /// or a plugin's library and parts), and over a plugin checked as the host's (<see cref="ConventionOptions.AsPlugin"/>)
    /// if the host declares it with <see cref="ConventionScope.Startup"/>;</item>
    /// <item>at startup, over every plugin, if the app declares it in its assemblies (the ones its IoC manager scans,
    /// so not in a test project) with <see cref="ConventionScope.Startup"/>. A plugin's own rules never run at
    /// startup.</item>
    /// </list>
    /// <para>A rule marked so is a concrete class implementing <see cref="IConventionRule"/> with a public parameterless
    /// constructor and a name of its own; otherwise finding it fails (and so does startup, for the app's). It is
    /// stateless: at startup one instance checks several plugins in parallel.</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class ConventionRuleAttribute : Attribute
    {
    }
}
