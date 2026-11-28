using A5Soft.CARMA.Application.Navigation.Actions.Model;
using System;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// The options of an entity action (<see cref="EntityActionBuilder{TEntity}"/>).
    /// </summary>
    /// <typeparam name="TEntity">the entity type</typeparam>
    public sealed class EntityActionOptions<TEntity>
        where TEntity : class
    {
        private readonly ActionDeclaration _action;


        internal EntityActionOptions(ActionDeclaration action)
        {
            _action = action;
        }


        /// <summary>
        /// The GUI asks the use case's confirmation question (from its metadata,
        /// <see cref="Domain.Metadata.IUseCaseMetadata.GetConfirmationQuestion"/>; required) before running the action;
        /// <c>{0}</c> in it is the target's description. When a list repeats the action for its selected rows, it asks
        /// the bulk confirmation question instead (<see cref="Domain.Metadata.IUseCaseMetadata.GetBulkConfirmationQuestion"/>;
        /// then required too).
        /// </summary>
        public EntityActionOptions<TEntity> Confirm()
        {
            _action.RequiresConfirmation = true;
            return this;
        }

        /// <summary>
        /// The action deletes the entity: its rows are removed from every list of the scope and its open form or details
        /// view is closed (<see cref="ActionOutcome.TargetRemoved"/>, <see cref="ActionCatalog.GetViewChange"/>). Execute
        /// only.
        /// </summary>
        public EntityActionOptions<TEntity> Removes()
        {
            ActionCollector.Require(_action.Kind == ActionKind.Execute, _action, "only an Execute action removes its entity");
            ActionCollector.Require(_action.Replacements.Count < 1, _action, "an action removing its entity replaces no rows");
            _action.RemovesEntity = true;
            return this;
        }

        /// <summary>
        /// The action is available on an open form of the entity only while the condition holds; otherwise it is shown
        /// disabled.
        /// </summary>
        /// <param name="condition">the condition on the loaded entity</param>
        public EntityActionOptions<TEntity> When(Func<TEntity, bool> condition)
        {
            if (null == condition) throw new ArgumentNullException(nameof(condition));
            _action.Conditions.Add((typeof(TEntity), o => condition((TEntity)o)));
            return this;
        }

        /// <summary>
        /// The action is available on a row or details view of the type only while the condition holds; otherwise it is
        /// shown disabled.
        /// </summary>
        /// <param name="condition">the condition on the row or details view</param>
        /// <typeparam name="TTarget">a row type or details view type of the entity, or a row type offering or tracking it</typeparam>
        public EntityActionOptions<TEntity> When<TTarget>(Func<TTarget, bool> condition) where TTarget : class
        {
            if (null == condition) throw new ArgumentNullException(nameof(condition));
            _action.Conditions.Add((typeof(TTarget), o => condition((TTarget)o)));
            return this;
        }

        /// <summary>
        /// Once the action has run, the rows of the type showing the entity, in every list of the scope, are replaced
        /// by new ones (rows of other types: see <see cref="ActionCatalog.GetRowChange"/>). Execute only.
        /// </summary>
        /// <param name="replace">makes the new row from the old one</param>
        /// <typeparam name="TRow">a row type of the entity, or a row type tracking it</typeparam>
        public EntityActionOptions<TEntity> Replace<TRow>(Func<TRow, TRow> replace) where TRow : class
        {
            if (null == replace) throw new ArgumentNullException(nameof(replace));
            AddReplacement(typeof(TRow), null, (r, x) => replace((TRow)r));
            return this;
        }

        /// <summary>
        /// Once the action has run, the rows of the type showing the entity, in every list of the scope, are replaced
        /// by new ones made with the use case result (rows of other types: see <see cref="ActionCatalog.GetRowChange"/>).
        /// Execute only.
        /// </summary>
        /// <param name="replace">makes the new row from the old one and the use case result</param>
        /// <typeparam name="TRow">a row type of the entity, or a row type tracking it</typeparam>
        /// <typeparam name="TResult">the use case result type, or a base of it</typeparam>
        public EntityActionOptions<TEntity> Replace<TRow, TResult>(Func<TRow, TResult, TRow> replace) where TRow : class
        {
            if (null == replace) throw new ArgumentNullException(nameof(replace));
            AddReplacement(typeof(TRow), typeof(TResult), (r, x) => replace((TRow)r, (TResult)x));
            return this;
        }


        private void AddReplacement(Type rowType, Type resultType, Func<object, object, object> replace)
        {
            ActionCollector.Require(_action.Kind == ActionKind.Execute, _action, "only an Execute action replaces rows");
            ActionCollector.Require(!_action.RemovesEntity, _action, "an action removing its entity replaces no rows");
            ActionCollector.Require(!_action.Replacements.Exists(r => r.RowType == rowType), _action,
                $"replaces {rowType.Name} twice");
            _action.Replacements.Add((rowType, resultType, replace));
        }
    }
}
