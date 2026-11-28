using A5Soft.CARMA.Application.Navigation.Actions.Model;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Declares the actions of a query result row type of its own, typically one that is not an entity's (a balance,
    /// a summary line); shown in the row's context menu after the actions of its entities.
    /// </summary>
    /// <example>
    /// <code>
    /// public sealed class DebtorBalanceRowActions : RowActions&lt;DebtorBalanceRow&gt;
    /// {
    ///     protected override void Declare(RowActionBuilder&lt;DebtorBalanceRow&gt; a)
    ///     {
    ///         a.Navigate&lt;IFetchDebtorStatement&gt;(r =&gt; r.PersonId);
    ///         a.Execute&lt;ISendReminder&gt;(r =&gt; r.PersonId)
    ///             .When(r =&gt; r.Overdue &gt; 0)
    ///             .Replace&lt;ReminderResult&gt;((r, x) =&gt; r.WithReminder(x.SentAt));
    ///     }
    /// }
    /// </code>
    /// </example>
    /// <remarks>
    /// <para>A plugin may declare actions on the app's rows, with its own use cases.</para>
    /// <para>The row describes itself with <c>ToString()</c> (a short localized description), which fills <c>{0}</c> in
    /// the use case's confirmation question and success message.</para>
    /// </remarks>
    /// <typeparam name="TRow">the row type</typeparam>
    public abstract class RowActions<TRow> : ActionDeclarationBase
        where TRow : class
    {
        /// <summary>
        /// Declares the actions, in the order the GUI shows them.
        /// </summary>
        /// <param name="actions">the builder</param>
        protected abstract void Declare(RowActionBuilder<TRow> actions);

        internal sealed override void Collect(ActionCollector collector)
            => Declare(new RowActionBuilder<TRow>(collector));
    }
}
