using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Application.Navigation.Forms;
using A5Soft.CARMA.Application.Retry;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace A5Soft.CARMA.Application.Navigation.Actions.Services
{
    /// <summary>
    /// The framework's <see cref="IActionExecutor"/>.
    /// </summary>
    /// <remarks>
    /// <para>After a successful Execute action:</para>
    /// <list type="bullet">
    /// <item>on an entity: publishes the entity's change (deleted if the action removes it, updated otherwise, with the
    /// entity when the use case returns it); every list applies it to its rows (<see cref="ActionCatalog.GetRowChange"/>),
    /// and a form or details view of the entity that ran it reloads or closes;</item>
    /// <item>on a row of its own: the row changes as declared (<see cref="RowActionOptions{TRow}.Outcome"/>,
    /// <c>Replace</c>), through the outcome;</item>
    /// <item>a dedicated bulk use case: each selected row changes as declared, an entity's row through its published
    /// change, any other through the outcome;</item>
    /// <item>repeated per row: each row as the row's action does;</item>
    /// <item>on a list without rows: the list is refreshed if declared;</item>
    /// <item>a user menu item: nothing to update; one that starts or ends a session marks the outcome
    /// (<see cref="ActionOutcome.SessionChanged"/>).</item>
    /// </list>
    /// <para>A failure is caught: a business exception gives its message, a lost authentication its own
    /// <see cref="ActionFailure"/>, and anything else is an internal error (a bug), logged once under a correlation id
    /// and described by the app (<see cref="IExceptionFactory.InternalError"/>).</para>
    /// </remarks>
    [DefaultServiceImplementation(typeof(IActionExecutor))]
    public sealed class ActionExecutor : IActionExecutor
    {
        private static readonly IReadOnlyList<object> NoRows = Array.Empty<object>();

        private readonly IServiceProvider _services;
        private readonly IFormResolver _forms;
        private readonly IChangeHub _hub;
        private readonly IMetadataProvider _metadata;
        private readonly IExceptionFactory _exceptions;
        private readonly IAuthenticationStateProvider _authentication;


        /// <summary>
        /// Creates the executor of a scope.
        /// </summary>
        /// <param name="services">the scope's services, to resolve the use cases</param>
        /// <param name="forms">the form resolver, for the navigations</param>
        /// <param name="hub">the scope's change hub, to publish the changes</param>
        /// <param name="metadata">the metadata provider, for the texts</param>
        /// <param name="exceptions">the app's exception factory</param>
        /// <param name="authentication">the scope's identity holder, whose logger carries the session id</param>
        public ActionExecutor(IServiceProvider services, IFormResolver forms, IChangeHub hub, IMetadataProvider metadata,
            IExceptionFactory exceptions, IAuthenticationStateProvider authentication)
        {
            _services = services ?? throw new ArgumentNullException(nameof(services));
            _forms = forms ?? throw new ArgumentNullException(nameof(forms));
            _hub = hub ?? throw new ArgumentNullException(nameof(hub));
            _metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
            _exceptions = exceptions ?? throw new ArgumentNullException(nameof(exceptions));
            _authentication = authentication ?? throw new ArgumentNullException(nameof(authentication));
        }


        /// <inheritdoc />
        public Task<ActionOutcome> ExecuteAsync(ActionItem action, object origin = null,
            CancellationToken cancellationToken = default)
        {
            if (null == action) throw new ArgumentNullException(nameof(action));
            if (!action.IsEnabled) throw new InvalidOperationException($"The action {action} is disabled.");
            if (action.IsRepeated) throw new InvalidOperationException(
                $"The action {action} runs once per selected row: run it with {nameof(ExecuteEachAsync)}.");

            return RunAsync(action.Declaration, action.Source, action.Context, action.Identity, action.Selection,
                action.TargetDescription, origin, false, cancellationToken);
        }

        /// <inheritdoc />
        public async IAsyncEnumerable<ActionOutcome> ExecuteEachAsync(ActionItem action, object origin = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (null == action) throw new ArgumentNullException(nameof(action));
            if (!action.IsEnabled) throw new InvalidOperationException($"The action {action} is disabled.");

            if (!action.IsRepeated)
            {
                yield return await ExecuteAsync(action, origin, cancellationToken).ConfigureAwait(false);
                yield break;
            }

            var item = action.Declaration.RepeatedAction;
            foreach (var row in action.Selection)
            {
                if (cancellationToken.IsCancellationRequested) yield break;

                var identity = item.TargetKind == ActionTargetKind.Entity ? EntityReferences.RowIdentity(row) : null;
                var outcome = await RunAsync(item, (object)identity ?? row, row, identity, NoRows,
                    EntityReferences.Describe(row), origin, true, cancellationToken).ConfigureAwait(false);

                yield return outcome;

                // the rows not yet run would fail the same way
                if (outcome.Status == ActionStatus.Cancelled || outcome.IsTransient
                    || outcome.Failure == ActionFailure.NotAuthenticated) yield break;
            }
        }


        private async Task<ActionOutcome> RunAsync(ActionDeclaration declaration, object source, object target,
            IDomainEntityReference identity, IReadOnlyList<object> selection, string description, object origin,
            bool inSequence, CancellationToken cancellationToken)
        {
            if (declaration.Kind == ActionKind.Navigate || declaration.Kind == ActionKind.Dialog)
                return Navigate(declaration, target, identity, description);

            object result;
            try
            {
                var useCase = _services.GetService(declaration.UseCaseType) ?? throw new InvalidOperationException(
                    $"The use case {declaration.UseCaseType.FullName} is not registered.");
                var arguments = null == declaration.Argument ? null : new[] { declaration.Argument(source) };
                result = await declaration.Invoker.InvokeAsync(useCase, arguments, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                return Fail(ex, cancellationToken, target, description, inSequence);
            }

            var dedicatedBulk = declaration.IsBulk && !declaration.IsRepeated;
            var message = ActionTexts.Fill(_metadata.GetUseCaseMetadata(declaration.UseCaseType)?.GetSuccessMessage(),
                dedicatedBulk ? (object)selection.Count : description);
            if (declaration.Kind == ActionKind.Download)
                return ActionOutcome.Done(target, description, result, message, null, false, false, false);

            var changes = new List<EntityChange>();
            var rowChanges = new List<RowChange>();
            var refreshList = false;
            var refreshTarget = false;
            var targetRemoved = false;

            switch (declaration.TargetKind)
            {
                case ActionTargetKind.Entity:
                    var (resultType, resultId) = EntityReferences.OfReference(result);
                    var entity = null != resultType && EntityReferences.Same(resultId, identity) ? result : null;
                    changes.Add(new EntityChange(identity, declaration.RemovesEntity
                        ? EntityChangeKind.Deleted : EntityChangeKind.Updated, origin, declaration, result, entity));
                    if (null != EntityReferences.OfReference(target).EntityType)
                    {
                        targetRemoved = declaration.RemovesEntity;
                        refreshTarget = !targetRemoved;
                    }
                    break;   // rows, in every list, through the change

                case ActionTargetKind.Row:
                    rowChanges.Add(Declared(declaration, target, result));
                    break;

                case ActionTargetKind.UserMenu:
                    var item = ActionOutcome.Done(target, description, result, message, null, false, false, false);
                    return declaration.EndsSession ? item.WithSession(result as CarmaIdentity) : item;

                default:
                    if (declaration.IsBulk)
                    {
                        foreach (var row in selection)
                        {
                            var rowChange = Declared(declaration, row, result);
                            var id = EntityReferences.RowIdentity(row);
                            if (null == id) rowChanges.Add(rowChange);
                            else if (rowChange.Outcome != RowOutcome.None) changes.Add(new EntityChange(id,
                                rowChange.Outcome == RowOutcome.Remove ? EntityChangeKind.Deleted : EntityChangeKind.Updated,
                                origin, declaration, result, null));
                        }
                    }
                    else refreshList = declaration.RowOutcome == RowOutcome.Refresh;
                    break;
            }

            var outcome = ActionOutcome.Done(target, description, result, message, rowChanges, refreshList,
                refreshTarget, targetRemoved);

            // the use case succeeded: a view failing to update does not make it fail
            try
            {
                foreach (var change in changes) _hub.Publish(change);
            }
            catch (Exception ex)
            {
                _authentication.Logger.LogError(ex);
                outcome.WithViewError(ex.MarkLogged());
            }

            return outcome;
        }

        private ActionOutcome Navigate(ActionDeclaration declaration, object target, IDomainEntityReference identity,
            string description)
        {
            var dialog = declaration.Kind == ActionKind.Dialog;
            try
            {
                var form = _forms.GetForm(declaration.UseCaseType, dialog) ?? throw new InvalidOperationException(
                    $"The use case {declaration.UseCaseType.FullName} has no {(dialog ? "dialog" : "form")} for the scope.");
                var reference = declaration.TargetKind == ActionTargetKind.Entity
                    ? identity : declaration.Reference?.Invoke(target);
                var request = new NavigationRequest(declaration.UseCaseType, form, dialog,
                    null == reference ? NavigationMode.New : declaration.Mode, reference,
                    declaration.NavigationArgument?.Invoke(target));
                return ActionOutcome.Navigated(request, target, description);
            }
            catch (Exception ex)
            {
                return Fail(ex, CancellationToken.None, target, description, false);
            }
        }

        private static RowChange Declared(ActionDeclaration declaration, object row, object result)
        {
            if (declaration.RowOutcome != RowOutcome.Replace) return new RowChange(row, declaration.RowOutcome);
            return new RowChange(row, RowOutcome.Replace, declaration.GetReplacement(row)(row, result));
        }

        private ActionOutcome Fail(Exception exception, CancellationToken cancellationToken, object target,
            string description, bool inSequence)
        {
            if (exception.IsCancellation(cancellationToken)) return ActionOutcome.Cancelled(target, description, exception);

            var transient = null != exception.ToTransientException();
            string Prefixed(string message) => inSequence && !string.IsNullOrEmpty(message) && !string.IsNullOrEmpty(description)
                ? $"{description}: {message}" : message;

            if (null != exception.ToNotAuthenticatedException()) return ActionOutcome.Failed(target, description,
                ActionFailure.NotAuthenticated, exception, null, null, transient);

            var business = exception.GetHierarchy().OfType<BusinessException>().FirstOrDefault();
            if (null != business) return ActionOutcome.Failed(target, description, ActionFailure.Business, exception,
                Prefixed(business.Message), null, transient);

            // a bug: logged once, always under a correlation id the user can quote
            var correlationId = exception.GetCorrelationId();
            if (!exception.IsLogged() || null == correlationId)
            {
                correlationId = correlationId ?? Guid.NewGuid().ToString("N");
                _authentication.Logger.LogError($"An action has failed, correlation id {correlationId}.", exception);
                exception.MarkLogged(correlationId);
            }

            string text = null;
            try
            {
                text = _exceptions.InternalError(exception, correlationId)?.Message;
            }
            catch (Exception ex)
            {
                _authentication.Logger.LogError(ex);
            }

            return ActionOutcome.Failed(target, description, ActionFailure.InternalError, exception, Prefixed(text),
                correlationId, transient);
        }
    }
}
