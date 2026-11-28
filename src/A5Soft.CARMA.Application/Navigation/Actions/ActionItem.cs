using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Domain;
using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// An action bound to its target, as the GUI shows it: a button, a context menu item. Made by the
    /// <see cref="IActionProvider"/> and run by the <see cref="IActionExecutor"/>; only shown for what the scope's
    /// identity may invoke (and, for pages and dialogs, has a form for).
    /// </summary>
    /// <remarks>The target's description and the confirmation question are made on first access: a GUI that only needs
    /// <see cref="IsEnabled"/> (e.g. a grid's row buttons) never calls the target's <c>ToString()</c>.</remarks>
    public sealed class ActionItem
    {
        private readonly Func<string> _describe;
        private readonly string _questionTemplate;
        private readonly int? _questionCount;
        private string _description;
        private bool _described;
        private string _question;
        private bool _questioned;


        internal ActionItem(ActionDeclaration declaration, string menuTitle, string buttonTitle, string helpUri,
            string questionTemplate, int? questionCount, bool isEnabled, string group, Type groupEntityType,
            object source, object context, IDomainEntityReference identity, IReadOnlyList<object> selection,
            Func<string> describe)
        {
            Declaration = declaration;
            MenuTitle = menuTitle;
            ButtonTitle = buttonTitle;
            HelpUri = helpUri;
            _questionTemplate = questionTemplate;
            _questionCount = questionCount;
            IsEnabled = isEnabled;
            Group = group;
            GroupEntityType = groupEntityType;
            Source = source;
            Context = context;
            Identity = identity;
            Selection = selection;
            _describe = describe;
        }


        /// <summary>Gets the declaration.</summary>
        public ActionDeclaration Declaration { get; }

        /// <summary>Gets what the action does.</summary>
        public ActionKind Kind => Declaration.Kind;

        /// <summary>Gets the use case interface.</summary>
        public Type UseCaseType => Declaration.UseCaseType;

        /// <summary>Gets whether the action runs for the selected rows (once, or once per row).</summary>
        public bool IsBulk => Declaration.IsBulk;

        /// <summary>Gets whether the action runs once per selected row: run it with
        /// <see cref="IActionExecutor.ExecuteEachAsync"/>.</summary>
        public bool IsRepeated => Declaration.IsRepeated;

        /// <summary>Gets the text for a menu (e.g. a row's context menu): the use case's menu title
        /// (<see cref="Domain.Metadata.IUseCaseMetadata.GetMenuTitle"/>, with the metadata provider's fallback).</summary>
        public string MenuTitle { get; }

        /// <summary>Gets the text for a button (e.g. of a form, a details view or a list): the use case's button title
        /// (<see cref="Domain.Metadata.IUseCaseMetadata.GetButtonTitle"/>, with the metadata provider's fallback).</summary>
        public string ButtonTitle { get; }

        /// <summary>Gets the use case's help address; null for none.</summary>
        public string HelpUri { get; }

        /// <summary>
        /// Gets the question the GUI asks before running the action (<c>Confirm()</c>): with the target's description
        /// filled in, or for an action on a selection the number of selected rows (a repeated action asks the use
        /// case's bulk confirmation question); null if the action runs without asking.
        /// </summary>
        public string ConfirmationQuestion
        {
            get
            {
                if (_questioned) return _question;
                _question = null == _questionTemplate ? null : ActionTexts.Fill(_questionTemplate,
                    _questionCount.HasValue ? (object)_questionCount.Value : TargetDescription);
                _questioned = true;
                return _question;
            }
        }

        /// <summary>Gets whether the action can run now (its conditions hold, an action on a selection has rows
        /// selected and every row qualifies); a disabled action may be shown disabled or hidden, as the GUI prefers.</summary>
        public bool IsEnabled { get; }

        /// <summary>Gets whether the action deletes or removes what it runs on, e.g. to show it in red.</summary>
        public bool IsDestructive => Declaration.RemovesEntity || Declaration.RowOutcome == RowOutcome.Remove;

        /// <summary>Gets the group of a row's context menu: null for the row's own actions, the entity's display name for
        /// the actions of an entity the row offers.</summary>
        public string Group { get; }

        /// <summary>Gets the entity type of <see cref="Group"/>; null for the row's own actions.</summary>
        public Type GroupEntityType { get; }

        /// <summary>Gets the identity of the entity the action runs on; null for row and list actions.</summary>
        public IDomainEntityReference Identity { get; }

        /// <summary>Gets the target: the row, the loaded entity or the details view; null for a list action.</summary>
        public object Context { get; }

        /// <summary>Gets the selected rows of an action on a selection; empty otherwise.</summary>
        public IReadOnlyList<object> Selection { get; }

        /// <summary>Gets the description of a single target (its <c>ToString()</c>, or an offered entity's description);
        /// null for an action on a list or a selection.</summary>
        public string TargetDescription
        {
            get
            {
                if (_described) return _description;
                _description = _describe?.Invoke();
                _described = true;
                return _description;
            }
        }

        /// <summary>What the declaration's argument is made from: the identity, the row or the selection.</summary>
        internal object Source { get; }


        /// <inheritdoc />
        public override string ToString() => $"{ButtonTitle} ({Declaration})";
    }
}
