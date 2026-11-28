using A5Soft.CARMA.Application.Navigation.Actions.Model;
using System;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// The options of a list action (<see cref="ListActionBuilder{TRow}"/>).
    /// </summary>
    /// <typeparam name="TRow">the row type of the list</typeparam>
    public sealed class ListActionOptions<TRow>
        where TRow : class
    {
        private readonly ActionDeclaration _action;


        internal ListActionOptions(ActionDeclaration action)
        {
            _action = action;
        }


        /// <summary>
        /// The GUI asks the use case's confirmation question (from its metadata,
        /// <see cref="Domain.Metadata.IUseCaseMetadata.GetConfirmationQuestion"/>; required) before running the action;
        /// for a dedicated bulk use case, <c>{0}</c> in it is the number of selected rows.
        /// </summary>
        public ListActionOptions<TRow> Confirm()
        {
            _action.RequiresConfirmation = true;
            return this;
        }

        /// <summary>
        /// A bulk action is available only while the condition holds for every selected row; otherwise it is shown
        /// disabled. Bulk only.
        /// </summary>
        /// <param name="condition">the condition on a selected row</param>
        public ListActionOptions<TRow> When(Func<TRow, bool> condition)
        {
            if (null == condition) throw new ArgumentNullException(nameof(condition));
            ActionCollector.Require(_action.IsBulk, _action, "only a bulk action has a condition on rows");
            _action.Conditions.Add((typeof(TRow), o => condition((TRow)o)));
            return this;
        }

        /// <summary>
        /// What happens once the action has run: for a bulk action, to each selected row (<see cref="RowOutcome.Remove"/>,
        /// <see cref="RowOutcome.Refresh"/>; for a replacement, use <see cref="Replace{TResult}"/>); for an action
        /// without rows, to the list (<see cref="RowOutcome.Refresh"/>). Default: <see cref="RowOutcome.None"/>.
        /// Execute only.
        /// </summary>
        /// <param name="outcome">the outcome</param>
        public ListActionOptions<TRow> Outcome(RowOutcome outcome)
        {
            ActionCollector.Require(_action.Kind == ActionKind.Execute, _action, "only an Execute action changes rows");
            ActionCollector.Require(outcome != RowOutcome.Replace, _action, "a replacement is declared with Replace");
            ActionCollector.Require(_action.IsBulk || outcome != RowOutcome.Remove, _action,
                "an action without rows removes none");
            ActionCollector.Require(_action.Replacements.Count < 1, _action, "the rows are replaced already");
            _action.RowOutcome = outcome;
            return this;
        }

        /// <summary>
        /// Once a bulk action has run, each selected row is replaced by a new one. Bulk Execute only.
        /// </summary>
        /// <param name="replace">makes the new row from the old one</param>
        public ListActionOptions<TRow> Replace(Func<TRow, TRow> replace)
        {
            if (null == replace) throw new ArgumentNullException(nameof(replace));
            SetReplacement(null, (r, x) => replace((TRow)r));
            return this;
        }

        /// <summary>
        /// Once a bulk action has run, each selected row is replaced by a new one made with the use case result. Bulk
        /// Execute only.
        /// </summary>
        /// <param name="replace">makes the new row from the old one and the use case result</param>
        /// <typeparam name="TResult">the use case result type, or a base of it</typeparam>
        public ListActionOptions<TRow> Replace<TResult>(Func<TRow, TResult, TRow> replace)
        {
            if (null == replace) throw new ArgumentNullException(nameof(replace));
            SetReplacement(typeof(TResult), (r, x) => replace((TRow)r, (TResult)x));
            return this;
        }


        private void SetReplacement(Type resultType, Func<object, object, object> replace)
        {
            ActionCollector.Require(_action.Kind == ActionKind.Execute && _action.IsBulk, _action,
                "only a bulk Execute action replaces rows");
            ActionCollector.Require(_action.RowOutcome == RowOutcome.None, _action, "the row outcome is declared already");
            _action.RowOutcome = RowOutcome.Replace;
            _action.Replacements.Add((typeof(TRow), resultType, replace));
        }
    }
}
