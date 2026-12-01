using System;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Declares the localized texts of a use case (class or interface) by a resource key: button title, menu title,
    /// confirmation questions, success message as well as help uri for the respective help file/resource topic. The
    /// texts are resource entries named <c>{Key}_{Member}</c> in the resources declared by the assembly that declares
    /// the type (<see cref="DisplayResourcesAttribute"/>).
    /// </summary>
    /// <remarks>
    /// <para>Members: <see cref="ButtonTitleMember"/>, <see cref="MenuTitleMember"/>,
    /// <see cref="ConfirmationQuestionMember"/>, <see cref="BulkConfirmationQuestionMember"/>,
    /// <see cref="SuccessMessageMember"/> and <see cref="HelpUriMember"/>.</para>
    /// <para>Inherited class is obviously a different entity,
    /// therefore this attribute can only be used either on concrete (final)
    /// use case (class) or on use case interface (used for business metadata).</para>
    /// <para>Formatting conventions of the texts the GUI shows for an action (in every culture):</para>
    /// <list type="bullet">
    /// <item>ConfirmationQuestion and SuccessMessage: <c>{0}</c> is the description of the
    /// target, the <c>ToString()</c> of the entity, details view or row the action runs on (e.g. "Delete the invoice
    /// {0}?"); for a use case that itself handles a selection (a dedicated bulk use case), <c>{0}</c> is the number of
    /// selected rows.</item>
    /// <item>BulkConfirmationQuestion: <c>{0}</c> is the number of selected rows, when the action runs once
    /// per selected row (e.g. "Delete {0} invoices?").</item>
    /// <item>Only <c>{0}</c> is filled in; a text without it is shown as written. Literal braces are doubled
    /// (<c>{{</c>, <c>}}</c>).</item>
    /// <item>When an action runs once per selected row, a failure message is shown as "{description}: {message}": a
    /// text does not repeat the description of the item.</item>
    /// </list>
    /// <para>Only that the texts are well-formed format strings is checked automatically
    /// (<c>A5Soft.CARMA.Application.Conventions.CarmaConventions</c>); what <c>{0}</c> means is a convention. Which texts a
    /// use case needs depends on how the app uses it, so none is required by the resource checks. The declaring
    /// assembly declares <see cref="DisplayResourcesAttribute"/> (<see cref="Conventions.DomainConventions"/>).</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface,
        AllowMultiple = false, Inherited = false)]
    public sealed class UseCaseDescriptionAttribute : Attribute
    {
        #region Constants

        /// <summary>The member holding the button title (or a tooltip for an action icon).</summary>
        public const string ButtonTitleMember = "ButtonTitle";

        /// <summary>The member holding the (main or context) menu title.</summary>
        public const string MenuTitleMember = "MenuTitle";

        /// <summary>The member holding the confirmation question (a format string, see the remarks).</summary>
        public const string ConfirmationQuestionMember = "ConfirmationQuestion";

        /// <summary>The member holding the bulk confirmation question (a format string, see the remarks).</summary>
        public const string BulkConfirmationQuestionMember = "BulkConfirmationQuestion";

        /// <summary>The member holding the success message (a format string, see the remarks).</summary>
        public const string SuccessMessageMember = "SuccessMessage";

        /// <summary>The member holding the help uri.</summary>
        public const string HelpUriMember = "HelpUri";

        #endregion

        /// <summary>
        /// Declares the texts of a use case.
        /// </summary>
        /// <param name="key">the resource key</param>
        public UseCaseDescriptionAttribute(string key)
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
