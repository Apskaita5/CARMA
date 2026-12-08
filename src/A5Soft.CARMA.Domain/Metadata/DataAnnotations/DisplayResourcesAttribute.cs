using System;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Declares a resource type holding the localized texts for the keys used by the assembly's
    /// <see cref="DisplayAttribute"/>, <see cref="ClassDescriptionAttribute"/>, <see cref="UseCaseDescriptionAttribute"/>
    /// and <see cref="MethodDescriptionAttribute"/>.
    /// </summary>
    /// <remarks>
    /// <para>Applied at assembly level, once per resource type: <c>[assembly: DisplayResources(typeof(Resources))]</c>.
    /// A key is looked up in the resource types in ascending <see cref="Order"/>, the first entry found wins; so a
    /// plugin declares its own resources first and the host's after them, reusing the host's concepts and overriding
    /// a host text where it needs to. Resource types of the same order are looked up in the order the attributes are
    /// read, which the compiler does not guarantee: give each its own order.</para>
    /// <para>Declared per assembly: an assembly does not use another's declarations (a plugin declares the host's
    /// resource type itself, if it uses the host's texts).</para>
    /// <para>The texts of a member are resolved through the assembly that declares it (for an inherited property,
    /// the assembly of the base type).</para>
    /// <para>The resource type is a generated resource class (resx designer) with a static property of type
    /// <see cref="System.Resources.ResourceManager"/>. To be used by another assembly (a plugin), it must be public
    /// (the resx designer default is internal).</para>
    /// <para>Conventions: an assembly declaring any of the attributes above declares at least one resource type;
    /// metadata construction throws otherwise (<see cref="DefaultMetadataProvider"/>). Every declared resource type is
    /// valid, the resources hold the required texts in every culture and hold no orphan texts (checked by
    /// <c>A5Soft.CARMA.Application.Conventions.CarmaConventions</c>).</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
    public sealed class DisplayResourcesAttribute : Attribute
    {
        /// <summary>
        /// Declares a resource type.
        /// </summary>
        /// <param name="resourceType">a resource class with a static <see cref="System.Resources.ResourceManager"/>
        /// property</param>
        public DisplayResourcesAttribute(Type resourceType)
        {
            ResourceType = resourceType ?? throw new ArgumentNullException(nameof(resourceType));
        }


        /// <summary>
        /// Gets the resource type.
        /// </summary>
        public Type ResourceType { get; }

        /// <summary>
        /// Gets or sets the lookup order: lower first (default 0).
        /// </summary>
        public int Order { get; set; }
    }
}
