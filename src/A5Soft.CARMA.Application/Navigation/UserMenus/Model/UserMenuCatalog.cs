using A5Soft.CARMA.Application.IoC;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation.Actions;
using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.UnitTests;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Application.Navigation.UserMenus.Model
{
    /// <summary>
    /// The user menu declared by the app (<see cref="UserMenuDefinition"/>) and the plugins
    /// (<see cref="IPluginMenu.ExtendUserMenu"/>), validated. Built by <see cref="IoCManagerBase"/> at startup and added
    /// to the container. Immutable.
    /// </summary>
    /// <remarks>
    /// Startup refuses (and <c>UnitTests.CarmaConventions</c> reports for an assembly):
    /// <list type="bullet">
    /// <item>more than one definition; a definition without a public parameterless constructor, or whose <c>Build</c>
    /// throws (e.g. a second profile);</item>
    /// <item>an item whose use case is not a use case interface, or is tenant scoped (the user menu is the same in every
    /// tenant; entering and leaving a tenant aside); the same use case twice;</item>
    /// <item>an Execute item (leave tenant and log out included) whose use case does not take no argument; an enter use
    /// case not taking the tenant's identifier (a string);</item>
    /// <item>a tenants query that takes an argument or does not return a list of its rows;</item>
    /// <item>a plugin's item with a use case not its own, or whose <c>ExtendUserMenu</c> throws.</item>
    /// </list>
    /// <c>Confirm()</c> on a use case without a confirmation question is refused on first use
    /// (<see cref="IUserMenuProvider.GetMenu"/>), as the metadata provider does not exist yet at startup.
    /// </remarks>
    public sealed class UserMenuCatalog
    {
        private readonly object _metadataLock = new object();
        private volatile bool _metadataChecked;


        private UserMenuCatalog(UserMenuParts parts)
        {
            Parts = parts;
            Declarations = parts?.All.ToList() ?? new List<ActionDeclaration>();
        }


        /// <summary>Gets every item of the user menu, the tenant entering one included.</summary>
        public IReadOnlyList<ActionDeclaration> Declarations { get; }

        /// <summary>Gets whether the app or a plugin declares a user menu.</summary>
        public bool IsDeclared => null != Parts;

        internal UserMenuParts Parts { get; }


        /// <summary>
        /// Checks, once, the items against the use case metadata.
        /// </summary>
        /// <exception cref="InvalidOperationException">the message lists every violation; thrown on every call until
        /// fixed</exception>
        internal void CheckMetadata(IMetadataProvider metadata)
        {
            if (_metadataChecked) return;
            lock (_metadataLock)
            {
                if (_metadataChecked) return;

                var violations = GetMetadataViolations(metadata);
                if (violations.Count > 0) throw new InvalidOperationException(
                    ConventionViolation.Format("The user menu cannot be shown", violations));

                _metadataChecked = true;
            }
        }

        /// <summary>
        /// Gets the violations of the items against the use case metadata: <c>Confirm()</c> needs a confirmation question.
        /// </summary>
        internal List<ConventionViolation> GetMetadataViolations(IMetadataProvider metadata)
        {
            if (null == metadata) throw new ArgumentNullException(nameof(metadata));

            return Declarations.Where(d => d.RequiresConfirmation && string.IsNullOrWhiteSpace(
                    metadata.GetUseCaseMetadata(d.UseCaseType)?.GetConfirmationQuestion()))
                .Select(d => new ConventionViolation(d.DeclaringType, string.Empty, $"{d.UseCaseType.Name}: Confirm() " +
                    "needs a confirmation question in the use case metadata"))
                .ToList();
        }


        /// <summary>
        /// Builds the catalog from the scanned definitions and the accepted plugins.
        /// </summary>
        /// <exception cref="InvalidOperationException">the message lists every violation</exception>
        internal static UserMenuCatalog Create(IEnumerable<Type> definitionTypes, IEnumerable<PluginAssembly> plugins)
        {
            var (catalog, violations) = Build(definitionTypes, plugins);
            if (violations.Count > 0) throw new InvalidOperationException(
                ConventionViolation.Format("The user menu cannot be registered", violations));
            return catalog;
        }

        /// <summary>
        /// Builds the catalog, collecting the violations.
        /// </summary>
        /// <returns>the catalog (meaningful only without violations) and the violations</returns>
        internal static (UserMenuCatalog Catalog, List<ConventionViolation> Violations) Build(
            IEnumerable<Type> definitionTypes, IEnumerable<PluginAssembly> plugins)
        {
            var violations = new List<ConventionViolation>();
            var definitions = (definitionTypes ?? Enumerable.Empty<Type>()).Distinct().ToList();
            var accepted = (plugins ?? Enumerable.Empty<PluginAssembly>())
                .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

            foreach (var extra in definitions.Skip(1)) violations.Add(new ConventionViolation(extra, string.Empty,
                $"defines a user menu, which {definitions[0].FullName} does already: an app has at most one"));

            UserMenuParts parts = null;
            if (definitions.Count > 0)
            {
                var type = definitions[0];
                parts = new UserMenuParts(type);
                if (null == type.GetConstructor(Type.EmptyTypes))
                    violations.Add(new ConventionViolation(type, string.Empty, "has no public parameterless constructor"));
                else
                {
                    try
                    {
                        ((UserMenuDefinition)Activator.CreateInstance(type)).Collect(parts);
                    }
                    catch (Exception ex)
                    {
                        var inner = ex is TargetInvocationException tie && null != tie.InnerException ? tie.InnerException : ex;
                        violations.Add(new ConventionViolation(type, string.Empty,
                            $"cannot declare the user menu: {inner.Message}"));
                    }
                }
            }

            foreach (var plugin in accepted.Where(p => null != p.Menu))
            {
                var pluginParts = parts ?? new UserMenuParts(plugin.Menu.GetType());
                var before = pluginParts.PluginItems.Count;
                try
                {
                    plugin.Menu.ExtendUserMenu(new PluginUserMenuBuilder(pluginParts, plugin));
                }
                catch (Exception ex)
                {
                    violations.Add(new ConventionViolation(plugin.Menu.GetType(), nameof(IPluginMenu.ExtendUserMenu),
                        $"cannot extend the user menu: {ex.Message}"));
                }

                if (null == parts && pluginParts.PluginItems.Count > before) parts = pluginParts;
            }

            if (null == parts) return (new UserMenuCatalog(null), violations);

            var seen = new HashSet<Type>();
            foreach (var item in parts.All)
            {
                void Refuse(string message) => violations.Add(new ConventionViolation(item.DeclaringType, string.Empty,
                    $"{item.UseCaseType.Name}: {message}"));

                if (!ActionCatalog.IsUseCase(item.UseCaseType))
                {
                    Refuse($"{item.UseCaseType.FullName} is not a use case interface");
                    continue;
                }

                if (null != item.PluginId && item.UseCaseType.Assembly != accepted.First(p => p.Id == item.PluginId).Assembly)
                {
                    Refuse("a plugin adds user menu items with its own use cases only");
                    continue;
                }

                if (!seen.Add(item.UseCaseType)) Refuse("is in the user menu twice");

                var session = item == parts.Tenants?.Enter || item == parts.LeaveTenant;
                if (!session && item.UseCaseType.IsDefined(typeof(TenantScopedAttribute), false))
                    Refuse("is tenant scoped, but the user menu is the same in every tenant");

                if (item.Kind == ActionKind.Execute) ActionCatalog.Bind(item, Refuse);
            }

            var tenants = parts.Tenants;
            if (null != tenants)
            {
                void Refuse(string message) => violations.Add(new ConventionViolation(parts.DeclaringType, string.Empty,
                    $"{tenants.QueryUseCaseType.Name}: {message}"));

                if (!ActionCatalog.IsUseCase(tenants.QueryUseCaseType))
                    Refuse($"{tenants.QueryUseCaseType.FullName} is not a use case interface");
                else if (tenants.QueryUseCaseType.IsDefined(typeof(TenantScopedAttribute), false))
                    Refuse("is tenant scoped, but the enterable tenants are asked for outside a tenant too");
                else if (!UseCaseMethod.TryGet(tenants.QueryUseCaseType, out var query, out var error))
                    Refuse($"the use case {error}");
                else if (query.ParameterTypes.Count > 0)
                    Refuse($"{query.Method.Name} takes {query.ParameterTypes.Count} argument(s): the tenants query takes none");
                else if (null == query.ResultType
                    || !typeof(IEnumerable<>).MakeGenericType(tenants.RowType).IsAssignableFrom(query.ResultType))
                    Refuse($"{query.Method.Name} does not return a list of {tenants.RowType.Name}");
                else tenants.Query = query;
            }

            return (new UserMenuCatalog(parts), violations);
        }
    }
}
