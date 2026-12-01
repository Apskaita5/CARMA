using System;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Declares the localized texts of a property (or an enum value) by a resource key: the texts are resource entries
    /// named <c>{Key}_{Member}</c> (e.g. <c>Client_Code_Name</c>) in the resources declared by the assembly that
    /// declares the property (<see cref="DisplayResourcesAttribute"/>).
    /// </summary>
    /// <remarks>
    /// <para>Members: <see cref="NameMember"/>, <see cref="ShortNameMember"/>, <see cref="DescriptionMember"/>,
    /// <see cref="PromptMember"/>, <see cref="EditHintMember"/> and <see cref="NullValueMember"/>. A property that
    /// differs from its concept in any member uses a key of its own with all of its members.</para>
    /// <para>A key is a string the app chooses and keeps stable: a concept key (shared by every property of the same
    /// meaning, e.g. a client's code on the entity, its lookup and its query results) or an entity specific key.
    /// Keep the keys as constants (e.g. a static class hierarchy in the localization assembly); never derive them by
    /// reflection, as a rename would orphan the translations.</para>
    /// <para>Conventions: the declaring assembly declares <see cref="DisplayResourcesAttribute"/> (checked when the
    /// metadata is built, <see cref="Conventions.DomainConventions"/>); in every culture the resources hold Name and
    /// Description for a property key and Name for an enum value key (checked by
    /// <c>A5Soft.CARMA.Application.Conventions.CarmaConventions</c>); ShortName falls back to Name; Prompt and EditHint
    /// make sense for editable properties that are not bool, NullValue only for nullable values and lookups (it is
    /// ignored otherwise). Not on technical properties (ids, foreign keys): a property without it still has metadata,
    /// displayed by its split name.</para>
    /// <para>Named the same as <c>System.ComponentModel.DataAnnotations.DisplayAttribute</c>, which CARMA does not
    /// use: a file importing both namespaces has to qualify one of them.</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class DisplayAttribute : Attribute
    {
        /// <summary>The member holding the name (a field label).</summary>
        public const string NameMember = "Name";

        /// <summary>The member holding the short name (a grid column header).</summary>
        public const string ShortNameMember = "ShortName";

        /// <summary>The member holding the description (a tooltip).</summary>
        public const string DescriptionMember = "Description";

        /// <summary>The member holding the prompt (a watermark of an input).</summary>
        public const string PromptMember = "Prompt";

        /// <summary>The member holding the edit hint (how to fill in the value).</summary>
        public const string EditHintMember = "EditHint";

        /// <summary>The member holding the text for a null value.</summary>
        public const string NullValueMember = "NullValue";

        /// <summary>The order of a field without an explicit <see cref="Order"/>.</summary>
        public const int DefaultOrder = 10000;


        private int? _order;


        /// <summary>
        /// Creates a new display attribute.
        /// </summary>
        /// <param name="key">the resource key (a concept or entity specific key)</param>
        public DisplayAttribute(string key)
        {
            if (key.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(key));
            Key = key.Trim();
        }


        /// <summary>
        /// Gets the resource key.
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// Gets or sets the display order; <see cref="DefaultOrder"/> if not set (use <see cref="GetOrder"/> to tell).
        /// For an enum value, the order in its choice list.
        /// </summary>
        public int Order
        {
            get => _order ?? DefaultOrder;
            set => _order = value;
        }


        /// <summary>
        /// Gets the display order if set explicitly; otherwise null.
        /// </summary>
        public int? GetOrder() => _order;
    }
}
