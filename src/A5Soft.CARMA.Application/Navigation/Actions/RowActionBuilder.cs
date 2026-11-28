using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Domain;
using System;
using System.Linq.Expressions;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Declares the actions of a row type (<see cref="RowActions{TRow}"/>).
    /// </summary>
    /// <typeparam name="TRow">the row type</typeparam>
    public sealed class RowActionBuilder<TRow>
        where TRow : class
    {
        private readonly ActionCollector _collector;


        internal RowActionBuilder(ActionCollector collector)
        {
            _collector = collector;
        }


        /// <summary>Opens the use case's page or window with an entity the row refers to as the reference.</summary>
        /// <param name="reference">gets the reference from the row, e.g. <c>r =&gt; r.PersonId</c></param>
        /// <param name="mode">how the form opens: <see cref="NavigationMode.Edit"/> (the default),
        /// <see cref="NavigationMode.Copy"/> or <see cref="NavigationMode.CreateFor"/></param>
        /// <param name="argument">gets an additional argument from the row; null for none</param>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public RowActionOptions<TRow> Navigate<TUseCase>(Func<TRow, IDomainEntityReference> reference,
            NavigationMode mode = NavigationMode.Edit, Func<TRow, object> argument = null) where TUseCase : class
            => Form<TUseCase>(ActionKind.Navigate, reference ?? throw new ArgumentNullException(nameof(reference)), mode, argument);

        /// <summary>Opens the use case's page or window with no reference, e.g. a report with criteria from the row.</summary>
        /// <param name="mode">how the form opens: only <see cref="NavigationMode.New"/> takes no reference</param>
        /// <param name="argument">gets an additional argument from the row; null for none</param>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public RowActionOptions<TRow> Navigate<TUseCase>(NavigationMode mode = NavigationMode.New,
            Func<TRow, object> argument = null) where TUseCase : class
            => Form<TUseCase>(ActionKind.Navigate, null, mode, argument);

        /// <summary>Opens the use case's dialog with an entity the row refers to as the reference.</summary>
        /// <param name="reference">gets the reference from the row</param>
        /// <param name="mode">how the dialog opens, as for <see cref="Navigate{TUseCase}(Func{TRow, IDomainEntityReference}, NavigationMode, Func{TRow, object})"/></param>
        /// <param name="argument">gets an additional argument from the row; null for none</param>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public RowActionOptions<TRow> Dialog<TUseCase>(Func<TRow, IDomainEntityReference> reference,
            NavigationMode mode = NavigationMode.Edit, Func<TRow, object> argument = null) where TUseCase : class
            => Form<TUseCase>(ActionKind.Dialog, reference ?? throw new ArgumentNullException(nameof(reference)), mode, argument);

        /// <summary>Opens the use case's dialog with no reference.</summary>
        /// <param name="mode">how the dialog opens: only <see cref="NavigationMode.New"/> takes no reference</param>
        /// <param name="argument">gets an additional argument from the row; null for none</param>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public RowActionOptions<TRow> Dialog<TUseCase>(NavigationMode mode = NavigationMode.New,
            Func<TRow, object> argument = null) where TUseCase : class
            => Form<TUseCase>(ActionKind.Dialog, null, mode, argument);

        /// <summary>Invokes the use case, which takes no argument.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public RowActionOptions<TRow> Execute<TUseCase>() where TUseCase : class
            => Invoke<TUseCase>(ActionKind.Execute, null);

        /// <summary>Invokes the use case with an argument from the row.</summary>
        /// <param name="argument">gets the argument from the row, e.g. <c>r =&gt; r.PersonId</c></param>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public RowActionOptions<TRow> Execute<TUseCase>(Expression<Func<TRow, object>> argument) where TUseCase : class
            => Invoke<TUseCase>(ActionKind.Execute, argument ?? throw new ArgumentNullException(nameof(argument)));

        /// <summary>Invokes the use case, which takes no argument, and gives its file to the GUI.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public RowActionOptions<TRow> Download<TUseCase>() where TUseCase : class
            => Invoke<TUseCase>(ActionKind.Download, null);

        /// <summary>Invokes the use case with an argument from the row and gives its file to the GUI.</summary>
        /// <param name="argument">gets the argument from the row</param>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public RowActionOptions<TRow> Download<TUseCase>(Expression<Func<TRow, object>> argument) where TUseCase : class
            => Invoke<TUseCase>(ActionKind.Download, argument ?? throw new ArgumentNullException(nameof(argument)));


        private RowActionOptions<TRow> Form<TUseCase>(ActionKind kind, Func<TRow, IDomainEntityReference> reference,
            NavigationMode mode, Func<TRow, object> argument)
        {
            var action = _collector.Add(ActionTargetKind.Row, typeof(TRow), null, kind, typeof(TUseCase));
            ActionCollector.Require((null == reference) == (mode == NavigationMode.New), action, null == reference
                ? $"mode {mode} needs a reference: give a reference selector"
                : "mode New takes no reference");
            action.Mode = mode;
            if (null != reference) action.Reference = r => reference((TRow)r);
            if (null != argument) action.NavigationArgument = r => argument((TRow)r);
            return new RowActionOptions<TRow>(action);
        }

        private RowActionOptions<TRow> Invoke<TUseCase>(ActionKind kind, Expression<Func<TRow, object>> argument)
        {
            var action = _collector.Add(ActionTargetKind.Row, typeof(TRow), null, kind, typeof(TUseCase));
            if (null != argument)
            {
                var (type, compiled) = ArgumentExpression.Of(argument);
                action.ArgumentType = type;
                action.Argument = r => compiled((TRow)r);
            }

            return new RowActionOptions<TRow>(action);
        }
    }
}
