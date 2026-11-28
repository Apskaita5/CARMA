using A5Soft.CARMA.Application.Navigation.Actions.Model;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Declares the actions of a list (<see cref="ListActions{TQueryUseCase, TRow}"/>).
    /// </summary>
    /// <typeparam name="TRow">the row type of the list</typeparam>
    public sealed class ListActionBuilder<TRow>
        where TRow : class
    {
        private readonly ActionCollector _collector;
        private readonly Type _queryUseCaseType;


        internal ListActionBuilder(ActionCollector collector, Type queryUseCaseType)
        {
            _collector = collector;
            _queryUseCaseType = queryUseCaseType;
        }


        /// <summary>Opens the use case's page or window for a new entity (<see cref="NavigationMode.New"/>, no
        /// reference).</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public ListActionOptions<TRow> Navigate<TUseCase>() where TUseCase : class
            => Add<TUseCase>(ActionKind.Navigate, false, null);

        /// <summary>Opens the use case's dialog for a new entity (<see cref="NavigationMode.New"/>, no reference).</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public ListActionOptions<TRow> Dialog<TUseCase>() where TUseCase : class
            => Add<TUseCase>(ActionKind.Dialog, false, null);

        /// <summary>Invokes the use case, which takes no argument.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public ListActionOptions<TRow> Execute<TUseCase>() where TUseCase : class
            => Add<TUseCase>(ActionKind.Execute, false, null);

        /// <summary>Invokes the use case, which takes no argument, and gives its file to the GUI.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public ListActionOptions<TRow> Download<TUseCase>() where TUseCase : class
            => Add<TUseCase>(ActionKind.Download, false, null);

        /// <summary>
        /// Invokes a dedicated use case once for the selected rows, all or nothing (e.g. claims submitted within one
        /// court session); available while at least one row is selected. For the same action merely repeated per row,
        /// use <see cref="Repeat{TUseCase}"/>.
        /// </summary>
        /// <param name="argument">gets the argument from the selected rows, e.g.
        /// <c>rows =&gt; rows.Select(r =&gt; r.Id).ToList()</c></param>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public ListActionOptions<TRow> Bulk<TUseCase>(Expression<Func<IReadOnlyList<TRow>, object>> argument)
            where TUseCase : class
            => Add<TUseCase>(ActionKind.Execute, true, argument ?? throw new ArgumentNullException(nameof(argument)));

        /// <summary>Invokes a dedicated use case once for the selected rows and gives its file to the GUI.</summary>
        /// <param name="argument">gets the argument from the selected rows</param>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public ListActionOptions<TRow> BulkDownload<TUseCase>(Expression<Func<IReadOnlyList<TRow>, object>> argument)
            where TUseCase : class
            => Add<TUseCase>(ActionKind.Download, true, argument ?? throw new ArgumentNullException(nameof(argument)));

        /// <summary>
        /// Runs the row's Execute action with the use case once per selected row: the action declared on the row's
        /// entity (<see cref="EntityActions{TEntity}"/>) or on the row type (<see cref="RowActions{TRow}"/>), with all of
        /// its options (conditions, confirmation, replacements, removal). The rows run one at a time, each its own use
        /// case call: a failed row does not stop the others, a transient failure (a service unavailable) does
        /// (<see cref="IActionExecutor.ExecuteEachAsync"/>). The confirmation, if the action asks one, is the use case's
        /// bulk confirmation question. For batches that are large or must be all or nothing, write a dedicated use case
        /// (<see cref="Bulk{TUseCase}"/>).
        /// </summary>
        /// <typeparam name="TUseCase">the use case of the row's Execute action</typeparam>
        public void Repeat<TUseCase>() where TUseCase : class
            => _collector.Add(ActionTargetKind.List, typeof(TRow), _queryUseCaseType, ActionKind.Execute,
                typeof(TUseCase), true, true);


        private ListActionOptions<TRow> Add<TUseCase>(ActionKind kind, bool isBulk,
            Expression<Func<IReadOnlyList<TRow>, object>> argument)
        {
            var action = _collector.Add(ActionTargetKind.List, typeof(TRow), _queryUseCaseType, kind, typeof(TUseCase), isBulk);
            if (null != argument)
            {
                var (type, compiled) = ArgumentExpression.Of(argument);
                action.ArgumentType = type;
                action.Argument = rows => compiled(((IEnumerable)rows).Cast<TRow>().ToList());
            }

            return new ListActionOptions<TRow>(action);
        }
    }
}
