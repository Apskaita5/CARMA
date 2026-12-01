using System;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Declares the localized texts of an entity type by a resource key: entity (edit) form captions, headers and menu
    /// items for creating a new instance, as well as a help uri for the respective help file/resource topic. The texts
    /// are resource entries named <c>{Key}_{Member}</c> in the resources declared by the assembly that declares the
    /// type (<see cref="DisplayResourcesAttribute"/>).
    /// </summary>
    /// <remarks>
    /// <para>Members: <see cref="NameForNewMember"/>, <see cref="NameForOldMember"/> and <see cref="HelpUriMember"/>
    /// (a help uri may differ per culture, so it is a resource as well).</para>
    /// <para>An inherited class is obviously a different entity, therefore this attribute can only be used either on a
    /// concrete (final) business entity (class) or on a business entity interface used for business metadata
    /// (that inherits <see cref="IDomainObject"/>). A type without its own takes the one of the most specific of its
    /// domain object interfaces (incl. inherited ones) that declares it; several unrelated interfaces declaring one is
    /// a convention violation (<see cref="Conventions.DomainConventions"/>).</para>
    /// <para>Conventions: every type shown to a user carries it; the declaring assembly declares
    /// <see cref="DisplayResourcesAttribute"/> (checked when the metadata is built,
    /// <see cref="Conventions.DomainConventions"/>); in every culture the resources hold <see cref="NameForNewMember"/>
    /// for the key, and <see cref="NameForOldMember"/> as well for an entity type, i.e. one with an identity
    /// (<see cref="IDomainEntity{T}"/>); singletons, query results, lookups, criteria and command parameters need
    /// only NameForNew (checked by <c>A5Soft.CARMA.Application.Conventions.CarmaConventions</c>).</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface,
        AllowMultiple = false, Inherited = false)]
    public sealed class ClassDescriptionAttribute : Attribute
    {
        #region Constants

        /// <summary>The member holding the caption for a new instance.</summary>
        public const string NameForNewMember = "NameForNew";

        /// <summary>The member holding the caption for an existing instance.</summary>
        public const string NameForOldMember = "NameForOld";

        /// <summary>The member holding the help uri.</summary>
        public const string HelpUriMember = "HelpUri";

        #endregion

        /// <summary>
        /// Declares the texts of an entity type.
        /// </summary>
        /// <param name="key">the resource key</param>
        public ClassDescriptionAttribute(string key)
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
