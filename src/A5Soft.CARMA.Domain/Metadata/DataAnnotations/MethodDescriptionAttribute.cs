using System;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Declares the localized texts of a class method by a resource key, used for an action button tooltip. The texts
    /// are resource entries named <c>{Key}_{Member}</c> in the resources declared by the assembly that declares the
    /// method (<see cref="DisplayResourcesAttribute"/>).
    /// </summary>
    /// <remarks>
    /// <para>Members: <see cref="NameMember"/>.</para>
    /// <para>Methods on business entities are used for (internal) business calculations only, as any interaction with
    /// "external world" is managed by use cases. Therefore method descriptions can only be applied to class methods
    /// (incl. inherited: an override keeps the description of the method it overrides, unless it declares its own).
    /// They cannot be defined on business interfaces as their implementation are subject to the
    /// platform used (in rich entity models for winforms vs. javascript for web).</para>
    /// <para>Conventions: the declaring assembly declares <see cref="DisplayResourcesAttribute"/> (checked when the
    /// metadata is built, <see cref="Conventions.DomainConventions"/>); in every culture the resources hold
    /// <see cref="NameMember"/> for the key (checked by <c>A5Soft.CARMA.Application.Conventions.CarmaConventions</c>).</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class MethodDescriptionAttribute : Attribute
    {
        /// <summary>The member holding the name (a button tooltip).</summary>
        public const string NameMember = "Name";


        /// <summary>
        /// Declares the texts of a method.
        /// </summary>
        /// <param name="key">the resource key</param>
        public MethodDescriptionAttribute(string key)
        {
            if (key.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(key));
            Key = key.Trim();
        }


        /// <summary>
        /// Gets the resource key.
        /// </summary>
        public string Key { get; }
    }
}
