using A5Soft.CARMA.Application.Navigation.Actions.Model;
using System;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// The options of a row action (<see cref="RowActionBuilder{TRow}"/>).
    /// </summary>
    /// <typeparam name="TRow">the row type</typeparam>
    public sealed class RowActionOptions<TRow>
        where TRow : class
    {
        private readonly ActionDeclaration _action;


        internal RowActionOptions(ActionDeclaration action)
        {
            _action = action;
        }


        /// <summary>
        /// The GUI asks the use case's confirmation question (from its metadata,
        /// <see cref="Domain.Metadata.IUseCaseMetadata.GetConfirmationQuestion"/>; required) before running the action;
        /// <c>{0}</c> in it is the row's description. When a list repeats the action for its selected rows, it asks the
        /// bulk confirmation question instead (<see cref="Domain.Metadata.IUseCaseMetadata.GetBulkConfirmationQuestion"/>;
        /// then required too).
        /// </summary>
        public RowActionOptions<TRow> Confirm()
        {
            _action.RequiresConfirmation = true;
            return this;
        }

        /// <summary>
        /// The action is available only while the condition holds; otherwise it is shown disabled.
        /// </summary>
        /// <param name="condition">the condition on the row</param>
        public RowActionOptions<TRow> When(Func<TRow, bool> condition)
        {
            if (null == condition) throw new ArgumentNullException(nameof(condition));
            _action.Conditions.Add((typeof(TRow), o => condition((TRow)o)));
            return this;
        }

        /// <summary>
        /// What happens to the row once the action has run: <see cref="RowOutcome.Remove"/>,
        /// <see cref="RowOutcome.Refresh"/> or <see cref="RowOutcome.None"/> (the default); for a replacement, use
        /// <see cref="Replace(Func{TRow, TRow})"/>. Execute only.
        /// </summary>
        /// <param name="outcome">the outcome</param>
        public RowActionOptions<TRow> Outcome(RowOutcome outcome)
        {
            ActionCollector.Require(_action.Kind == ActionKind.Execute, _action, "only an Execute action changes its row");
            ActionCollector.Require(outcome != RowOutcome.Replace, _action, "a replacement is declared with Replace");
            ActionCollector.Require(_action.Replacements.Count < 1, _action, "the row is replaced already");
            _action.RowOutcome = outcome;
            return this;
        }

        /// <summary>
        /// Once the action has run, the row is replaced by a new one. Execute only.
        /// </summary>
        /// <param name="replace">makes the new row from the old one</param>
        public RowActionOptions<TRow> Replace(Func<TRow, TRow> replace)
        {
            if (null == replace) throw new ArgumentNullException(nameof(replace));
            SetReplacement(null, (r, x) => replace((TRow)r));
            return this;
        }

        /// <summary>
        /// Once the action has run, the row is replaced by a new one made with the use case result. Execute only.
        /// </summary>
        /// <param name="replace">makes the new row from the old one and the use case result</param>
        /// <typeparam name="TResult">the use case result type, or a base of it</typeparam>
        public RowActionOptions<TRow> Replace<TResult>(Func<TRow, TResult, TRow> replace)
        {
            if (null == replace) throw new ArgumentNullException(nameof(replace));
            SetReplacement(typeof(TResult), (r, x) => replace((TRow)r, (TResult)x));
            return this;
        }


        private void SetReplacement(Type resultType, Func<object, object, object> replace)
        {
            ActionCollector.Require(_action.Kind == ActionKind.Execute, _action, "only an Execute action changes its row");
            ActionCollector.Require(_action.RowOutcome == RowOutcome.None, _action, "the row outcome is declared already");
            _action.RowOutcome = RowOutcome.Replace;
            _action.Replacements.Add((typeof(TRow), resultType, replace));
        }
    }
}
