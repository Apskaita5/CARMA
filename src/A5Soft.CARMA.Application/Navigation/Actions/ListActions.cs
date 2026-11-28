using A5Soft.CARMA.Application.Navigation.Actions.Model;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Declares the actions of a list, the result of a query use case: with no row (create, export), with the selected
    /// rows at once (a dedicated bulk use case, all or nothing), or once per selected row (an existing row action,
    /// repeated). The GUI shows them as the list's buttons (<see cref="IActionProvider.ForList"/>).
    /// </summary>
    /// <example>
    /// <code>
    /// public sealed class InvoiceListActions : ListActions&lt;IFetchInvoiceList, InvoiceListItem&gt;
    /// {
    ///     protected override void Declare(ListActionBuilder&lt;InvoiceListItem&gt; a)
    ///     {
    ///         a.Navigate&lt;ICreateInvoice&gt;();
    ///         a.Repeat&lt;IDeleteInvoice&gt;();                        // the entity's action, once per selected row
    ///         a.Bulk&lt;ISubmitClaims&gt;(rows =&gt; rows.Select(r =&gt; r.Id).ToList())   // one use case, one scope
    ///             .Confirm()
    ///             .When(r =&gt; !r.IsSubmitted)
    ///             .Replace&lt;SubmitResult&gt;((r, x) =&gt; r.WithSubmitted(x.Session));
    ///     }
    /// }
    /// </code>
    /// </example>
    /// <remarks>A plugin may declare actions on the app's lists, with its own use cases.</remarks>
    /// <typeparam name="TQueryUseCase">the query use case interface whose result the list shows</typeparam>
    /// <typeparam name="TRow">the row type of the list</typeparam>
    public abstract class ListActions<TQueryUseCase, TRow> : ActionDeclarationBase
        where TQueryUseCase : class
        where TRow : class
    {
        /// <summary>
        /// Declares the actions, in the order the GUI shows them.
        /// </summary>
        /// <param name="actions">the builder</param>
        protected abstract void Declare(ListActionBuilder<TRow> actions);

        internal sealed override void Collect(ActionCollector collector)
            => Declare(new ListActionBuilder<TRow>(collector, typeof(TQueryUseCase)));
    }
}
