using A5Soft.CARMA.Application.Authorization.Authorizers;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Application.Navigation.Forms;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Collections.Generic;
using System.Linq;

namespace A5Soft.CARMA.Application.Navigation.Actions.Services
{
    /// <summary>
    /// The framework's <see cref="IActionProvider"/>.
    /// </summary>
    /// <remarks>
    /// <para>What does not depend on the row is worked out once per scope state and cached: whether each declaration
    /// is shown (plugins, tenant, authorization, form), the shown declarations per entity, row type and query, the
    /// use case texts and the group names. The cache belongs to the scope's identity and UI culture: a refreshed
    /// identity (<see cref="IAuthenticationStateProvider.NotifyIdentityChangedAsync"/>, e.g. after its permissions
    /// changed) or another culture starts a new one. Per row there remain the row's identity, the declared
    /// conditions, and on access its description and confirmation question (<see cref="ActionItem"/>).</para>
    /// <para>Thread safe: the cache is replaced, never changed, but for its lazily filled entries.</para>
    /// </remarks>
    [DefaultServiceImplementation(typeof(IActionProvider))]
    public sealed class ActionProvider : IActionProvider
    {
        private static readonly IReadOnlyList<object> NoRows = Array.Empty<object>();
        private static readonly IReadOnlyList<ActionItem> NoItems = Array.Empty<ActionItem>();

        private readonly ActionCatalog _actions;
        private readonly ActionScopeCache _scopes;


        /// <summary>
        /// Creates the provider of a scope.
        /// </summary>
        public ActionProvider(IAuthenticationStateProvider authentication, IAuthorizationProvider authorization,
            IMetadataProvider metadata, PluginCatalog plugins, ActionCatalog actions, IFormResolver forms)
        {
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _scopes = new ActionScopeCache(authentication, authorization, metadata, plugins, actions, forms);
        }


        /// <inheritdoc />
        public IReadOnlyList<ActionItem> ForReference(object target, Type currentUseCase = null)
        {
            if (null == target) throw new ArgumentNullException(nameof(target));

            var (entityType, id) = EntityReferences.OfReference(target);
            if (null == entityType) throw new ArgumentException($"{target.GetType().FullName} is neither a domain " +
                "entity (IDomainEntity<T>) nor a details view (EntityQueryResultBase<T>).", nameof(target));
            EntityReferences.EnsureDescribable(target.GetType());
            if (null == id) return NoItems;

            var scope = _scopes.Current;
            Func<string> describe = () => target.ToString();
            return scope.Shown(ActionTargetKind.Entity, entityType).Where(d => d.UseCaseType != currentUseCase)
                .Select(d => scope.Bind(d, id, target, id, NoRows, null, null, describe)).ToList();
        }

        /// <inheritdoc />
        public IReadOnlyList<ActionItem> ForRow(object row)
        {
            if (null == row) throw new ArgumentNullException(nameof(row));

            var rowType = row.GetType();
            EntityReferences.EnsureDescribable(rowType);
            var scope = _scopes.Current;
            var result = new List<ActionItem>();
            Func<string> describe = () => row.ToString();

            var ownType = EntityReferences.RowEntityType(rowType);
            var ownId = EntityReferences.RowIdentity(row);
            if (null != ownId)
                foreach (var d in scope.Shown(ActionTargetKind.Entity, ownType))
                    result.Add(scope.Bind(d, ownId, row, ownId, NoRows, null, null, describe));

            foreach (var (entityType, getId, getDescription) in _actions.GetShape(rowType)?.Offers
                ?? Enumerable.Empty<(Type, Func<object, IDomainEntityReference>, Func<object, string>)>())
            {
                var shown = scope.Shown(ActionTargetKind.Entity, entityType);
                if (shown.Count < 1) continue;

                var id = getId(row);
                if (null == id || EntityReferences.Same(id, ownId)) continue;

                var group = scope.GroupName(entityType);
                Func<string> describeOffered = () => getDescription(row) ?? string.Empty;
                foreach (var d in shown)
                    result.Add(scope.Bind(d, id, row, id, NoRows, group, entityType, describeOffered));
            }

            foreach (var d in scope.Shown(ActionTargetKind.Row, rowType))
                result.Add(scope.Bind(d, row, row, null, NoRows, null, null, describe));

            return result;
        }

        /// <inheritdoc />
        public IReadOnlyList<ActionItem> ForList(Type queryUseCaseType, IReadOnlyList<object> selection = null)
        {
            if (null == queryUseCaseType) throw new ArgumentNullException(nameof(queryUseCaseType));

            var rows = (IReadOnlyList<object>)(selection ?? NoRows).ToList();
            if (rows.Any(r => null == r)) throw new ArgumentException("The selection contains null.", nameof(selection));

            var scope = _scopes.Current;
            var result = new List<ActionItem>();
            foreach (var declaration in scope.Shown(ActionTargetKind.List, queryUseCaseType))
            {
                if (!declaration.IsBulk)
                {
                    result.Add(scope.Bind(declaration, null, null, null, NoRows, null, null, null));
                    continue;
                }

                var wrong = rows.FirstOrDefault(r => !declaration.TargetType.IsInstanceOfType(r));
                if (null != wrong) throw new ArgumentException($"The selection contains a {wrong.GetType().Name}, not a " +
                    $"{declaration.TargetType.Name} of the list {queryUseCaseType.Name}.", nameof(selection));

                result.Add(scope.Bind(declaration, rows, rows, null, rows, null, null, null));
            }

            return result;
        }
    }
}
