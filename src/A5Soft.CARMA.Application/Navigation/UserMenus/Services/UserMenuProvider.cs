using A5Soft.CARMA.Application.Authorization.Authorizers;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation.Actions;
using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Application.Navigation.Forms;
using A5Soft.CARMA.Application.Navigation.UserMenus.Model;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace A5Soft.CARMA.Application.Navigation.UserMenus.Services
{
    /// <summary>
    /// The framework's <see cref="IUserMenuProvider"/>. Shares the visibility rules, texts and cache of the actions
    /// (<see cref="Actions.Services.ActionProvider"/>); the tenants are not cached here, their query use case caches as
    /// it sees fit.
    /// </summary>
    [DefaultServiceImplementation(typeof(IUserMenuProvider))]
    public sealed class UserMenuProvider : IUserMenuProvider
    {
        private static readonly IReadOnlyList<object> NoRows = Array.Empty<object>();
        private static readonly IReadOnlyList<TenantEntry> NoTenants = Array.Empty<TenantEntry>();

        private readonly IAuthenticationStateProvider _authentication;
        private readonly PluginCatalog _plugins;
        private readonly UserMenuCatalog _menu;
        private readonly IServiceProvider _services;
        private readonly ActionScopeCache _scopes;


        /// <summary>
        /// Creates the provider of a scope.
        /// </summary>
        public UserMenuProvider(IAuthenticationStateProvider authentication, IAuthorizationProvider authorization,
            IMetadataProvider metadata, PluginCatalog plugins, ActionCatalog actions, IFormResolver forms,
            UserMenuCatalog menu, IServiceProvider services)
        {
            _authentication = authentication ?? throw new ArgumentNullException(nameof(authentication));
            _plugins = plugins ?? throw new ArgumentNullException(nameof(plugins));
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _services = services ?? throw new ArgumentNullException(nameof(services));
            _scopes = new ActionScopeCache(authentication, authorization, metadata, plugins, actions, forms);
        }


        /// <inheritdoc />
        public UserMenu GetMenu()
        {
            _menu.CheckMetadata(_scopes.Metadata);

            var identity = _authentication.Identity;
            var authenticated = null != identity && identity.IsAuthenticated;
            var header = new UserMenuHeader(identity?.IsAnonymous ?? true ? null : identity.UserName,
                identity?.IsAnonymous ?? true ? null : Initials(identity.UserName), authenticated,
                authenticated ? identity.TenantId : null);

            var parts = _menu.Parts;
            if (null == parts) return new UserMenu(header, false, null, null, null, null);

            var scope = _scopes.Current;
            Func<string> userName = () => identity?.UserName;
            ActionItem Bind(ActionDeclaration d) => null != d && scope.IsShown(d)
                ? scope.Bind(d, null, null, null, NoRows, null, null, userName) : null;

            if (!authenticated)
            {
                var login = Bind(parts.Login);
                return new UserMenu(header, false, null, null, null, null == login ? null : new[] { login });
            }

            var hasTenants = _plugins.IsTenantBased && null != parts.Tenants?.Query && scope.IsShown(parts.Tenants.Enter);
            var items = parts.Items.Select(Bind).Where(i => null != i).ToList();
            var pluginItems = parts.PluginItems.Select(p => Bind(p.Item)).Where(i => null != i).ToList();

            var session = new List<ActionItem>();
            if (header.IsInTenant) AddIfShown(session, Bind(parts.LeaveTenant));
            AddIfShown(session, Bind(parts.Logout));

            return new UserMenu(header, hasTenants, Bind(parts.Profile), items, pluginItems, session);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TenantEntry>> GetTenantsAsync(CancellationToken cancellationToken = default)
        {
            var identity = _authentication.Identity;
            var tenants = _menu.Parts?.Tenants;
            if (null == identity || !identity.IsAuthenticated || !_plugins.IsTenantBased || null == tenants?.Query)
                return NoTenants;

            var scope = _scopes.Current;
            if (!scope.IsShown(tenants.Enter)) return NoTenants;

            var query = _services.GetService(tenants.QueryUseCaseType) ?? throw new InvalidOperationException(
                $"The use case {tenants.QueryUseCaseType.FullName} is not registered.");
            var rows = await tenants.Query.InvokeAsync(query, null, cancellationToken).ConfigureAwait(false);

            var result = new List<TenantEntry>();
            foreach (var row in ((IEnumerable)rows ?? Array.Empty<object>()).Cast<object>().Where(r => null != r))
            {
                var id = tenants.Id(row);
                if (string.IsNullOrWhiteSpace(id)) continue;

                var name = tenants.Name(row);
                var current = string.Equals(id, identity.TenantId, StringComparison.OrdinalIgnoreCase);
                var enter = current ? null : scope.Bind(tenants.Enter, id, row, null, NoRows, null, null, () => name);
                result.Add(new TenantEntry(id, name, current, enter, row));
            }

            return result;
        }


        private static void AddIfShown(List<ActionItem> items, ActionItem item)
        {
            if (null != item) items.Add(item);
        }

        private static string Initials(string userName)
        {
            if (string.IsNullOrWhiteSpace(userName)) return null;
            var words = userName.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return words.Length == 1
                ? char.ToUpper(words[0][0]).ToString()
                : string.Concat(char.ToUpper(words[0][0]), char.ToUpper(words[words.Length - 1][0]));
        }
    }
}
