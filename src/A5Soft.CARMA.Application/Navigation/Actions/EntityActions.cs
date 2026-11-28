using A5Soft.CARMA.Application.Navigation.Actions.Model;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Declares the actions on an entity, wherever it appears: an open form of it or a details view of it
    /// (<see cref="IActionProvider.ForReference"/>), a query result row of it
    /// (<see cref="Domain.EntityQueryResultItemBase{T}"/>) and any row offering it
    /// (<see cref="RowBuilder{TRow}.Offers{TEntity}"/>). The use case gets the entity's identity
    /// (<see cref="Domain.DomainEntityIdentity{T}"/>); a page or dialog opens with it as the reference
    /// (<see cref="NavigationRequest"/>).
    /// </summary>
    /// <example>
    /// <code>
    /// public sealed class InvoiceActions : EntityActions&lt;Invoice&gt;
    /// {
    ///     protected override void Declare(EntityActionBuilder&lt;Invoice&gt; a)
    ///     {
    ///         a.Navigate&lt;IFetchInvoice&gt;();
    ///         a.Navigate&lt;ICreateInvoice&gt;(NavigationMode.Copy);
    ///         a.Execute&lt;IDeleteInvoice&gt;().Confirm().Removes();
    ///         a.Execute&lt;ISendInvoice&gt;()
    ///             .When(i =&gt; !i.IsSent)
    ///             .When&lt;InvoiceListItem&gt;(r =&gt; !r.IsSent)
    ///             .Replace&lt;InvoiceListItem, SendResult&gt;((r, x) =&gt; r.WithSent(x.By, x.At));
    ///         a.Download&lt;IPrintInvoice&gt;();
    ///     }
    /// }
    /// </code>
    /// </example>
    /// <remarks>
    /// <para>Several classes may declare actions on one entity: the app's and the plugins' (a plugin with its own use
    /// cases only, shown to the tenants it applies to).</para>
    /// <para>The entity, its rows and its details views describe themselves with <c>ToString()</c> (a short localized
    /// description), which fills <c>{0}</c> in the use case's confirmation question and success message.</para>
    /// </remarks>
    /// <typeparam name="TEntity">the entity type</typeparam>
    public abstract class EntityActions<TEntity> : ActionDeclarationBase
        where TEntity : class
    {
        /// <summary>
        /// Declares the actions, in the order the GUI shows them.
        /// </summary>
        /// <param name="actions">the builder</param>
        protected abstract void Declare(EntityActionBuilder<TEntity> actions);

        internal sealed override void Collect(ActionCollector collector)
            => Declare(new EntityActionBuilder<TEntity>(collector));
    }
}
