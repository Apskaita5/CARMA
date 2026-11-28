using A5Soft.CARMA.Application.Authorization.Authorizers;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation.Forms;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace A5Soft.CARMA.Application.Navigation.Actions.Model
{
    /// <summary>
    /// What the actions of a scope's identity in its UI culture have in common, worked out on first use and cached:
    /// whether each declaration is shown (plugins, tenant, authorization, form), the shown declarations per entity, row
    /// type and query, the use case texts and the group names; and the binding of a declaration to its target. Shared
    /// by the action provider and the user menu provider (<see cref="ActionScopeCache"/>).
    /// </summary>
    internal sealed class ActionScope
    {
        private readonly IAuthorizationProvider _authorization;
        private readonly IMetadataProvider _metadata;
        private readonly ActionCatalog _actions;
        private readonly IFormResolver _forms;
        private readonly HashSet<string> _plugins;
        private readonly bool _hasTenant;
        private readonly ConcurrentDictionary<ActionDeclaration, bool> _shown
            = new ConcurrentDictionary<ActionDeclaration, bool>();
        private readonly ConcurrentDictionary<(ActionTargetKind, Type), IReadOnlyList<ActionDeclaration>> _lists
            = new ConcurrentDictionary<(ActionTargetKind, Type), IReadOnlyList<ActionDeclaration>>();
        private readonly ConcurrentDictionary<ActionDeclaration, UseCaseTexts> _texts
            = new ConcurrentDictionary<ActionDeclaration, UseCaseTexts>();
        private readonly ConcurrentDictionary<Type, string> _groups = new ConcurrentDictionary<Type, string>();


        internal ActionScope(IAuthorizationProvider authorization, IMetadataProvider metadata, PluginCatalog plugins,
            ActionCatalog actions, IFormResolver forms, CarmaIdentity identity, string culture)
        {
            _authorization = authorization;
            _metadata = metadata;
            _actions = actions;
            _forms = forms;
            Identity = identity;
            Culture = culture;
            _plugins = new HashSet<string>(plugins.GetScopePlugins(identity).Select(p => p.Id),
                StringComparer.OrdinalIgnoreCase);
            _hasTenant = !string.IsNullOrWhiteSpace(identity?.TenantId);
        }


        internal CarmaIdentity Identity { get; }

        internal string Culture { get; }


        /// <summary>Gets the declarations shown for an entity type, a row type or a query, in declaration order.</summary>
        internal IReadOnlyList<ActionDeclaration> Shown(ActionTargetKind kind, Type type) => _lists.GetOrAdd((kind, type), k =>
        {
            IReadOnlyList<ActionDeclaration> declarations;
            switch (k.Item1)
            {
                case ActionTargetKind.Entity: declarations = _actions.ForEntity(k.Item2); break;
                case ActionTargetKind.Row: declarations = _actions.ForRow(k.Item2); break;
                default: declarations = _actions.ForList(k.Item2); break;
            }

            return declarations.Where(IsShown).ToList();
        });

        /// <summary>
        /// Gets whether a declaration is shown to the scope: its plugin applies to the scope (user menu items: any
        /// installed plugin, as the user menu is the same in every tenant), a tenant scoped use case only within a
        /// tenant, the identity may invoke it, and a page or dialog has a form.
        /// </summary>
        internal bool IsShown(ActionDeclaration declaration) => _shown.GetOrAdd(declaration, d =>
        {
            var useCase = d.UseCaseType;
            return (null == d.PluginId || d.TargetKind == ActionTargetKind.UserMenu || _plugins.Contains(d.PluginId))
                && (_hasTenant || !useCase.IsDefined(typeof(TenantScopedAttribute), false))
                && _authorization.GetAuthorizer(useCase).CanInvoke(Identity)
                && (d.Kind == ActionKind.Execute || d.Kind == ActionKind.Download
                    || _forms.HasForm(useCase, d.Kind == ActionKind.Dialog));
        });

        internal string GroupName(Type entityType) => _groups.GetOrAdd(entityType, t =>
        {
            var name = _metadata.GetEntityMetadata(t)?.GetDisplayNameForOld();
            return string.IsNullOrWhiteSpace(name) ? t.Name : name;
        });

        /// <summary>
        /// Binds a declaration to its target.
        /// </summary>
        internal ActionItem Bind(ActionDeclaration declaration, object source, object context,
            IDomainEntityReference identity, IReadOnlyList<object> selection, string group, Type groupEntityType,
            Func<string> describe)
        {
            var texts = Texts(declaration);

            bool enabled;
            if (declaration.IsRepeated)
                enabled = selection.Count > 0 && selection.All(r => declaration.IsAvailableFor(r)
                    && (declaration.RepeatedAction.TargetKind != ActionTargetKind.Entity || null != EntityReferences.RowIdentity(r)));
            else if (declaration.IsBulk) enabled = selection.Count > 0 && selection.All(declaration.IsAvailableFor);
            else enabled = null == context || declaration.IsAvailableFor(context);

            string questionTemplate = null;
            int? questionCount = null;
            if (declaration.RequiresConfirmation)
            {
                questionTemplate = declaration.IsRepeated ? texts.BulkQuestion : texts.Question;
                if (declaration.IsBulk) questionCount = selection.Count;
            }

            return new ActionItem(declaration, texts.MenuTitle, texts.ButtonTitle, texts.HelpUri, questionTemplate,
                questionCount, enabled, group, groupEntityType, source, context, identity, selection, describe);
        }


        private UseCaseTexts Texts(ActionDeclaration declaration) => _texts.GetOrAdd(declaration, d =>
        {
            var metadata = _metadata.GetUseCaseMetadata(d.UseCaseType);
            return new UseCaseTexts(Text(metadata?.GetMenuTitle(), d), Text(metadata?.GetButtonTitle(), d),
                metadata?.GetHelpUri(), metadata?.GetConfirmationQuestion(), metadata?.GetBulkConfirmationQuestion());
        });

        /// <summary>A title as the metadata gives it (with its own fallback); the interface name if it gives none.</summary>
        private static string Text(string title, ActionDeclaration declaration)
            => string.IsNullOrWhiteSpace(title) ? declaration.UseCaseType.Name : title;


        /// <summary>The texts of a use case in a culture.</summary>
        private sealed class UseCaseTexts
        {
            internal UseCaseTexts(string menuTitle, string buttonTitle, string helpUri, string question, string bulkQuestion)
            {
                MenuTitle = menuTitle;
                ButtonTitle = buttonTitle;
                HelpUri = helpUri;
                Question = question;
                BulkQuestion = bulkQuestion;
            }

            internal string MenuTitle { get; }
            internal string ButtonTitle { get; }
            internal string HelpUri { get; }
            internal string Question { get; }
            internal string BulkQuestion { get; }
        }
    }
}
