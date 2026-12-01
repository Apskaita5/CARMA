using A5Soft.CARMA.Application.Navigation.Actions.Model;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Describes what a query result row type adds beyond its own entity: the entities it offers the actions of (in
    /// its context menu, after its own), the entities whose changes concern it, and how it is remade from an updated
    /// entity without fetching. At most one per row type, declared with the row type (by the app for its rows, by a
    /// plugin for its own).
    /// </summary>
    /// <example>
    /// <code>
    /// public sealed class InvoiceListItemRows : RowDescription&lt;InvoiceListItem&gt;
    /// {
    ///     protected override void Describe(RowBuilder&lt;InvoiceListItem&gt; r)
    ///     {
    ///         r.From&lt;Invoice&gt;((row, invoice) =&gt; row.With(invoice.Number, invoice.Total, invoice.DueDate));
    ///         r.Offers&lt;Customer&gt;(x =&gt; x.CustomerId, x =&gt; x.CustomerName)
    ///          .From&lt;Customer&gt;((row, customer) =&gt; row.WithCustomerName(customer.Name));
    ///         r.Tracks&lt;Payment&gt;(x =&gt; x.LastPaymentId);
    ///     }
    /// }
    /// </code>
    /// </example>
    /// <remarks>
    /// <para>A row of an entity (<see cref="Domain.EntityQueryResultItemBase{T}"/>) offers and tracks its own entity
    /// without a description.</para>
    /// <para>Rows are never changed in place: a change replaces a row by a new one (e.g. made by a <c>With...</c>
    /// method), and a query result item exposes no public setter (checked by <c>Conventions.CarmaConventions</c>).</para>
    /// </remarks>
    /// <typeparam name="TRow">the row type</typeparam>
    public abstract class RowDescription<TRow> : ActionDeclarationBase
        where TRow : class
    {
        /// <summary>
        /// Describes the row type.
        /// </summary>
        /// <param name="row">the builder</param>
        protected abstract void Describe(RowBuilder<TRow> row);

        internal sealed override void Collect(ActionCollector collector)
        {
            var shape = new RowShape(typeof(TRow), collector.DeclaringType);
            Describe(new RowBuilder<TRow>(shape));
            collector.Rows.Add(shape);
        }
    }
}
