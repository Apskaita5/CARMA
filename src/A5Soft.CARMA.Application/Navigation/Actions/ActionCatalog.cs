using A5Soft.CARMA.Application.IoC;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.UnitTests;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Every action declared (<see cref="ActionDeclarationBase"/>), of the app and of the plugins, and every row
    /// description; tells views what to do after an entity change. Built and validated by <see cref="IoCManagerBase"/>
    /// at startup and added to the container. Immutable.
    /// </summary>
    /// <remarks>
    /// Startup refuses (and <c>UnitTests.CarmaConventions</c> reports for an assembly):
    /// <list type="bullet">
    /// <item>a declaration without a public parameterless constructor, or one whose <c>Declare</c> throws (e.g. an
    /// option that does not fit the action, a navigation mode that does not fit its reference);</item>
    /// <item>an action whose use case is not a use case interface; the same use case twice on one target;</item>
    /// <item>an Execute or Download action whose use case has no method to invoke (<see cref="UseCaseMethod"/>), or whose
    /// method does not take the argument the action gives (the entity's identity, the row's or the selection's
    /// argument, or none);</item>
    /// <item>a Download action whose method does not return a <see cref="FileContent"/>; a replacement whose result
    /// type the method does not return;</item>
    /// <item>a repeated action (<see cref="ListActionBuilder{TRow}.Repeat{TUseCase}"/>) without an Execute action of
    /// the use case for the row's entity or the row type;</item>
    /// <item>an entity action's condition or replacement for a type that is not a row or details view of the entity,
    /// nor a row offering or tracking it; a row made <c>From</c> an entity it does not show, offer or track;</item>
    /// <item>a target type (an entity, a row type of a row or list action, a described row type) that does not override
    /// <c>ToString()</c>;</item>
    /// <item>a list action whose query use case is not a use case interface; two descriptions of one row type;</item>
    /// <item>a plugin's action with a use case not its own, and a plugin's description of a row type not its own.</item>
    /// </list>
    /// <c>Confirm()</c> on a use case whose metadata has no confirmation question (or, repeated over a selection, no bulk
    /// confirmation question) is refused when the actions are first asked for (<see cref="IActionProvider"/>): the
    /// metadata comes from the app's <see cref="IMetadataProvider"/>, which does not exist yet at startup.
    /// </remarks>
    public sealed class ActionCatalog
    {
        private readonly IReadOnlyList<ActionDeclaration> _declarations;
        private readonly Dictionary<Type, RowShape> _shapes;
        private readonly ConcurrentDictionary<(ActionTargetKind, Type), IReadOnlyList<ActionDeclaration>> _byTarget
            = new ConcurrentDictionary<(ActionTargetKind, Type), IReadOnlyList<ActionDeclaration>>();
        private readonly ConcurrentDictionary<Type, RowShape> _shapeOf = new ConcurrentDictionary<Type, RowShape>();
        private readonly object _metadataLock = new object();
        private volatile bool _metadataChecked;


        private ActionCatalog(IReadOnlyList<ActionDeclaration> declarations, IEnumerable<RowShape> shapes)
        {
            _declarations = declarations;
            _shapes = shapes.ToDictionary(s => s.RowType);
        }


        /// <summary>Gets every action, the app's first, then the plugins' by identifier, each in declaration order.</summary>
        public IReadOnlyList<ActionDeclaration> Declarations => _declarations;


        /// <summary>
        /// Gets what a list does with one of its rows after a change (<see cref="IChangeHub"/>). A row is concerned if it
        /// is a row of the entity (<see cref="EntityQueryResultItemBase{T}"/>) or tracks it
        /// (<see cref="RowBuilder{TRow}.Tracks{TEntity}"/>, <see cref="RowBuilder{TRow}.Offers{TEntity}"/>). A concerned
        /// row is removed if it is the deleted entity's own; after an update it is replaced by the action's replacement
        /// for its type, or else remade from the updated entity the change carries (<see cref="RowBuilder{TRow}.From{TEntity}"/>);
        /// otherwise it is refreshed.
        /// </summary>
        /// <param name="change">the change</param>
        /// <param name="row">the row</param>
        /// <returns>what to do; <see cref="RowOutcome.None"/> if the row is not concerned</returns>
        public RowChange GetRowChange(EntityChange change, object row)
        {
            if (null == change) throw new ArgumentNullException(nameof(change));
            if (null == row) throw new ArgumentNullException(nameof(row));

            var shape = GetShape(row.GetType());
            var own = change.Concerns(EntityReferences.RowIdentity(row));
            var tracked = own || (shape?.Tracks.Any(t => t.EntityType == change.EntityType
                && change.Concerns(t.Id(row))) ?? false);
            if (!tracked) return new RowChange(row, RowOutcome.None);

            if (own && change.Kind == EntityChangeKind.Deleted) return new RowChange(row, RowOutcome.Remove);

            if (change.Kind == EntityChangeKind.Updated)
            {
                var replace = change.Action?.GetReplacement(row);
                if (null != replace) return new RowChange(row, RowOutcome.Replace, replace(row, change.Result));

                if (null != change.Entity && null != shape && shape.From.TryGetValue(change.EntityType, out var convert))
                {
                    var newRow = convert(row, change.Entity);
                    if (null != newRow) return new RowChange(row, RowOutcome.Replace, newRow);
                }
            }

            return new RowChange(row, RowOutcome.Refresh);
        }

        /// <summary>
        /// Gets whether a list fetches its rows again after a change: an entity was created whose type its rows show
        /// (<see cref="EntityQueryResultItemBase{T}"/>), offer or track, so the new entity may belong in the list or
        /// change rows that cannot know it yet. A list asks this once per change, before
        /// <see cref="GetRowChange"/> for its rows (which it may skip when refetching).
        /// </summary>
        /// <param name="change">the change</param>
        /// <param name="rowType">the row type of the list</param>
        public bool RefreshesList(EntityChange change, Type rowType)
        {
            if (null == change) throw new ArgumentNullException(nameof(change));
            if (null == rowType) throw new ArgumentNullException(nameof(rowType));
            if (change.Kind != EntityChangeKind.Created) return false;

            return EntityReferences.RowEntityType(rowType) == change.EntityType
                || (GetShape(rowType)?.Tracks.Any(t => t.EntityType == change.EntityType) ?? false);
        }

        /// <summary>
        /// Gets what an open form or details view of an entity does after a change: reload after its entity was
        /// updated, close after it was deleted. The form that made the change skips it (<see cref="EntityChange.Origin"/>).
        /// </summary>
        /// <param name="change">the change</param>
        /// <param name="target">the loaded entity (<see cref="IDomainEntity{T}"/>) or the details view
        /// (<see cref="EntityQueryResultBase{T}"/>) the form shows</param>
        /// <exception cref="ArgumentException">the object is neither</exception>
        public ViewChange GetViewChange(EntityChange change, object target)
        {
            if (null == change) throw new ArgumentNullException(nameof(change));
            if (null == target) throw new ArgumentNullException(nameof(target));

            var (entityType, id) = EntityReferences.OfReference(target);
            if (null == entityType) throw new ArgumentException(
                $"{target.GetType().FullName} is neither a domain entity nor a details view.", nameof(target));
            if (!change.Concerns(id)) return ViewChange.None;

            switch (change.Kind)
            {
                case EntityChangeKind.Updated: return ViewChange.Reload;
                case EntityChangeKind.Deleted: return ViewChange.Close;
                default: return ViewChange.None;
            }
        }


        internal IReadOnlyList<ActionDeclaration> ForEntity(Type entityType)
            => _byTarget.GetOrAdd((ActionTargetKind.Entity, entityType), k => _declarations
                .Where(d => d.TargetKind == ActionTargetKind.Entity && d.TargetType == k.Item2).ToList());

        internal IReadOnlyList<ActionDeclaration> ForRow(Type rowType)
            => _byTarget.GetOrAdd((ActionTargetKind.Row, rowType), k => _declarations
                .Where(d => d.TargetKind == ActionTargetKind.Row && d.TargetType.IsAssignableFrom(k.Item2)).ToList());

        internal IReadOnlyList<ActionDeclaration> ForList(Type queryUseCaseType)
            => _byTarget.GetOrAdd((ActionTargetKind.List, queryUseCaseType), k => _declarations
                .Where(d => d.TargetKind == ActionTargetKind.List && d.QueryUseCaseType == k.Item2).ToList());

        /// <summary>Gets the description of a row type or its nearest described base; null for none.</summary>
        internal RowShape GetShape(Type rowType) => _shapeOf.GetOrAdd(rowType, t => FindShape(t, _shapes));


        /// <summary>
        /// Checks, once, the declarations against the use case metadata.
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
                    ConventionViolation.Format("The actions cannot be shown", violations));

                _metadataChecked = true;
            }
        }

        /// <summary>
        /// Gets the violations of the declarations against the use case metadata: <c>Confirm()</c> needs a confirmation
        /// question, and repeated over a selection a bulk confirmation question.
        /// </summary>
        internal List<ConventionViolation> GetMetadataViolations(IMetadataProvider metadata)
        {
            if (null == metadata) throw new ArgumentNullException(nameof(metadata));

            var violations = new List<ConventionViolation>();
            foreach (var d in _declarations.Where(d => d.RequiresConfirmation))
            {
                var useCase = metadata.GetUseCaseMetadata(d.UseCaseType);
                var question = d.IsRepeated ? useCase?.GetBulkConfirmationQuestion() : useCase?.GetConfirmationQuestion();
                if (string.IsNullOrWhiteSpace(question)) violations.Add(new ConventionViolation(d.DeclaringType,
                    string.Empty, $"{d.Kind}{(d.IsRepeated ? " (repeated)" : string.Empty)} {d.UseCaseType.Name}: " +
                    $"Confirm() needs a {(d.IsRepeated ? "bulk confirmation" : "confirmation")} question in the use " +
                    "case metadata"));
            }

            return violations;
        }


        /// <summary>
        /// Builds the catalog from the scanned declaration types.
        /// </summary>
        /// <exception cref="InvalidOperationException">the message lists every violation</exception>
        internal static ActionCatalog Create(IEnumerable<Type> appDeclarationTypes,
            IEnumerable<(PluginAssembly Plugin, IEnumerable<Type> DeclarationTypes)> pluginDeclarations)
        {
            var (catalog, violations) = Build(appDeclarationTypes, pluginDeclarations);
            if (violations.Count > 0) throw new InvalidOperationException(
                ConventionViolation.Format("The actions cannot be registered", violations));
            return catalog;
        }

        /// <summary>
        /// Builds the catalog from the scanned declaration types, collecting the violations.
        /// </summary>
        /// <returns>the catalog (meaningful only without violations) and the violations</returns>
        internal static (ActionCatalog Catalog, List<ConventionViolation> Violations) Build(
            IEnumerable<Type> appDeclarationTypes,
            IEnumerable<(PluginAssembly Plugin, IEnumerable<Type> DeclarationTypes)> pluginDeclarations)
        {
            var violations = new List<ConventionViolation>();
            var actions = new List<ActionDeclaration>();
            var shapes = new List<RowShape>();
            var plugins = (pluginDeclarations ?? Enumerable.Empty<(PluginAssembly, IEnumerable<Type>)>())
                .OrderBy(p => p.Plugin.Id, StringComparer.OrdinalIgnoreCase).ToList();

            void Collect(Type type, PluginAssembly plugin)
            {
                if (null == type.GetConstructor(Type.EmptyTypes))
                {
                    violations.Add(new ConventionViolation(type, string.Empty, "has no public parameterless constructor"));
                    return;
                }

                var collector = new ActionCollector(type);
                try
                {
                    ((ActionDeclarationBase)Activator.CreateInstance(type)).Collect(collector);
                }
                catch (Exception ex)
                {
                    var inner = ex is TargetInvocationException tie && null != tie.InnerException ? tie.InnerException : ex;
                    violations.Add(new ConventionViolation(type, string.Empty, $"cannot declare its actions: {inner.Message}"));
                    return;
                }

                foreach (var action in collector.Actions) action.PluginId = plugin?.Id;
                actions.AddRange(collector.Actions);
                foreach (var shape in collector.Rows)
                {
                    if (null != plugin && !IsOwn(shape.RowType, plugin)) violations.Add(new ConventionViolation(type,
                        string.Empty, $"describes {shape.RowType.FullName}, which is not the plugin's own row type"));
                    else shapes.Add(shape);
                }
            }

            foreach (var type in (appDeclarationTypes ?? Enumerable.Empty<Type>()).Distinct()) Collect(type, null);
            foreach (var (plugin, types) in plugins)
                foreach (var type in types.Distinct()) Collect(type, plugin);

            foreach (var group in shapes.GroupBy(s => s.RowType).Where(g => g.Count() > 1))
                foreach (var shape in group.Skip(1)) violations.Add(new ConventionViolation(shape.DeclaringType,
                    string.Empty, $"describes {group.Key.FullName}, which {group.First().DeclaringType.FullName} does already"));

            var shapeByRow = shapes.GroupBy(s => s.RowType).ToDictionary(g => g.Key, g => g.First());
            foreach (var shape in shapeByRow.Values)
            {
                if (!DescribesItself(shape.RowType)) violations.Add(Undescribed(shape.DeclaringType, shape.RowType));
                var ownEntity = EntityReferences.RowEntityType(shape.RowType);
                foreach (var entityType in shape.From.Keys.Where(t => t != ownEntity
                    && !shape.Tracks.Any(x => x.EntityType == t)))
                    violations.Add(new ConventionViolation(shape.DeclaringType, string.Empty,
                        $"makes {shape.RowType.Name} from {entityType.Name}, which it neither shows, offers nor tracks"));
            }

            var pluginById = plugins.ToDictionary(p => p.Plugin.Id, p => p.Plugin, StringComparer.OrdinalIgnoreCase);
            var seen = new HashSet<(ActionTargetKind, Type, Type, bool)>();
            var undescribed = new HashSet<(Type, Type)>();
            foreach (var action in actions)
            {
                void Refuse(string message) => violations.Add(new ConventionViolation(action.DeclaringType,
                    string.Empty, $"{action.Kind}{(action.IsRepeated ? " (repeated)" : action.IsBulk ? " (bulk)" : string.Empty)} " +
                    $"{action.UseCaseType.Name}: {message}"));

                if (!IsUseCase(action.UseCaseType))
                {
                    Refuse($"{action.UseCaseType.FullName} is not a use case interface");
                    continue;
                }

                if (null != action.PluginId && action.UseCaseType.Assembly != pluginById[action.PluginId].Assembly)
                {
                    Refuse("a plugin declares actions with its own use cases only");
                    continue;
                }

                if (action.TargetKind == ActionTargetKind.List && !IsUseCase(action.QueryUseCaseType))
                    Refuse($"the list's query {action.QueryUseCaseType.FullName} is not a use case interface");

                var target = action.TargetKind == ActionTargetKind.List ? action.QueryUseCaseType : action.TargetType;
                if (!seen.Add((action.TargetKind, target, action.UseCaseType, action.IsBulk)))
                    Refuse($"is declared twice for {target.FullName}");

                if (!DescribesItself(action.TargetType) && undescribed.Add((action.DeclaringType, action.TargetType)))
                    violations.Add(Undescribed(action.DeclaringType, action.TargetType));

                if (action.TargetKind == ActionTargetKind.Entity)
                {
                    foreach (var targetType in action.Conditions.Select(c => c.TargetType)
                        .Concat(action.Replacements.Select(r => r.RowType))
                        .Where(t => t != action.TargetType).Distinct())
                    {
                        if (!ConcernsEntity(targetType, action.TargetType, shapeByRow)) Refuse(
                            $"{targetType.Name} is neither a row nor a details view of {action.TargetType.Name}, " +
                            "nor does it offer or track it");
                    }
                }

                if (action.IsRepeated) BindRepeated(action, actions, Refuse);
                else if (action.Kind == ActionKind.Execute || action.Kind == ActionKind.Download) Bind(action, Refuse);
            }

            return (new ActionCatalog(actions, shapeByRow.Values), violations);
        }


        private static void BindRepeated(ActionDeclaration action, List<ActionDeclaration> actions, Action<string> refuse)
        {
            var entityType = EntityReferences.RowEntityType(action.TargetType);
            var items = actions.Where(a => a.UseCaseType == action.UseCaseType && a.Kind == ActionKind.Execute && !a.IsBulk
                && ((a.TargetKind == ActionTargetKind.Entity && null != entityType && a.TargetType == entityType)
                    || (a.TargetKind == ActionTargetKind.Row && a.TargetType.IsAssignableFrom(action.TargetType))))
                .ToList();

            if (items.Count == 1)
            {
                action.RepeatedAction = items[0];   // its invoker, bound in its own turn, runs each row
            }
            else refuse(items.Count < 1
                ? $"no Execute action of the use case is declared for {action.TargetType.Name}'s entity or row type to repeat"
                : $"both {action.TargetType.Name}'s entity and its row type declare an Execute action of the use case: " +
                  "repeat one of them only");
        }

        internal static void Bind(ActionDeclaration action, Action<string> refuse)
        {
            if (!UseCaseMethod.TryGet(action.UseCaseType, out var invoker, out var error))
            {
                refuse($"the use case {error}");
                return;
            }

            var method = invoker.Method.Name;
            var takes = invoker.ParameterTypes.Count == 1 ? invoker.ParameterTypes[0] : null;
            if (invoker.ParameterTypes.Count > 1)
                refuse($"{method} takes {invoker.ParameterTypes.Count} arguments: an action gives at most one");
            else if (null == action.ArgumentType && null != takes)
                refuse($"{method} takes {takes.Name}, but the action gives no argument");
            else if (null != action.ArgumentType && null == takes)
                refuse($"the action gives {action.ArgumentType.Name}, but {method} takes no argument");
            else if (null != action.ArgumentType && !takes.IsAssignableFrom(action.ArgumentType))
                refuse($"the action gives {action.ArgumentType.Name}, but {method} takes {takes.Name}");

            if (action.Kind == ActionKind.Download && !typeof(FileContent).IsAssignableFrom(invoker.ResultType ?? typeof(void)))
                refuse($"{method} does not return a {nameof(FileContent)}");

            foreach (var (_, resultType, _) in action.Replacements.Where(r => null != r.ResultType))
            {
                if (null == invoker.ResultType || !resultType.IsAssignableFrom(invoker.ResultType))
                    refuse($"the replacement takes a {resultType.Name}, but {method} returns " +
                        $"{invoker.ResultType?.Name ?? "nothing"}");
            }

            action.Invoker = invoker;
        }

        internal static bool IsUseCase(Type type) => null != type && type.IsInterface
            && (type.IsDefined(typeof(UseCaseAttribute), false) || type.IsDefined(typeof(LocalUseCaseAttribute), false));

        private static bool IsOwn(Type type, PluginAssembly plugin)
            => type.Assembly == plugin.Assembly || type.Assembly == plugin.UiAssembly;

        /// <summary>An interface or abstract class leaves it to its implementations.</summary>
        private static bool DescribesItself(Type type)
            => type.IsInterface || type.IsAbstract || EntityReferences.HasOwnToString(type);

        private static ConventionViolation Undescribed(Type declaringType, Type targetType)
            => new ConventionViolation(declaringType, string.Empty, $"{targetType.Name} does not override ToString(): an " +
                "action target describes itself with a short localized description of its entity");

        private static bool ConcernsEntity(Type targetType, Type entityType, Dictionary<Type, RowShape> shapes)
        {
            if (EntityReferences.RowEntityType(targetType) == entityType) return true;
            if (EntityReferences.ReferenceEntityType(targetType) == entityType) return true;
            return FindShape(targetType, shapes)?.Tracks.Any(t => t.EntityType == entityType) ?? false;
        }

        private static RowShape FindShape(Type rowType, IReadOnlyDictionary<Type, RowShape> shapes)
        {
            for (var type = rowType; null != type && type != typeof(object); type = type.BaseType)
                if (shapes.TryGetValue(type, out var shape)) return shape;
            return null;
        }
    }
}
