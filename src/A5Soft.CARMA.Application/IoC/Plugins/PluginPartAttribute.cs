using System;

namespace A5Soft.CARMA.Application.IoC.Plugins
{
    /// <summary>
    /// Declares an assembly of a plugin besides its library, e.g. its domain assembly where the plugin is split into
    /// a domain and an application assembly as the app may be: the file <c>{assembly name}.dll</c> in the plugin's
    /// folder. Placed on the plugin library (the assembly with <see cref="PluginIdAttribute"/>), once per part.
    /// </summary>
    /// <remarks>
    /// <para>A part is loaded with the library (<see cref="IoCManagerBase.LoadPlugin"/>) and scanned with it as one:
    /// it may contain anything the library may (domain objects, lookups, use cases, services, actions, events), and
    /// the plugin's one-per-plugin rules apply across the library and its parts together (at most one
    /// <see cref="Navigation.IPluginMenu"/>; no identity type, no user menu definition). Its types belong to the
    /// plugin (<see cref="PluginAssembly.Owns"/>): tenant scoped with it, its trusted wire types, its use cases.</para>
    /// <para>Only the library declares parts: a part cannot declare parts of its own, and the UI companion stays a
    /// single assembly. A part may carry a <see cref="PluginIdAttribute"/> only for its own plugin.</para>
    /// <para><b>No sharing.</b> A part belongs to exactly one plugin: a part declared by two plugins, or one that is
    /// also an app or framework assembly, refuses the plugin. Shared code with CARMA types (domain objects, services,
    /// use cases) belongs in the app, which every plugin may reference; a plain library without them (a utility, a
    /// third-party package) is not a part and may be in several plugin folders, as any other dependency. Plugins
    /// never depend on each other: a plugin is switched on per tenant, its types are tenant scoped with it, and
    /// two plugins' copies of one assembly would load once, the first copy winning for both.</para>
    /// <para>An assembly in the plugin folder that is not declared is an ordinary dependency: loaded by the runtime
    /// when needed, never scanned.</para>
    /// </remarks>
    /// <example>
    /// <code>
    /// [assembly: PluginId("Acme.Billing", "Acme Billing")]
    /// [assembly: PluginPart("Acme.Billing.Domain")]
    /// </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public sealed class PluginPartAttribute : Attribute
    {
        /// <summary>
        /// Declares a part of the plugin.
        /// </summary>
        /// <param name="assemblyName">the simple name of the part's assembly, e.g. "Acme.Billing.Domain": the file
        /// <c>{assemblyName}.dll</c> in the plugin's folder</param>
        public PluginPartAttribute(string assemblyName)
        {
            if (string.IsNullOrWhiteSpace(assemblyName)) throw new ArgumentNullException(nameof(assemblyName));
            AssemblyName = assemblyName.Trim();
        }

        /// <summary>Gets the simple name of the part's assembly (compared ignoring case).</summary>
        public string AssemblyName { get; }

        /// <summary>Gets the file name of the part in the plugin's folder: <c>{AssemblyName}.dll</c>.</summary>
        public string FileName => AssemblyName + ".dll";
    }
}
