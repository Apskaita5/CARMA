using A5Soft.CARMA.Domain;
using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Application.Navigation.Actions.Model
{
    /// <summary>
    /// An action as declared, validated at startup (<see cref="ActionCatalog"/>). The <see cref="IActionProvider"/>
    /// binds it to a target as an <see cref="ActionItem"/>.
    /// </summary>
    public sealed class ActionDeclaration
    {
        private bool _requiresConfirmation;
        private bool _removesEntity;
        private RowOutcome _rowOutcome;


        internal ActionDeclaration(ActionTargetKind targetKind, Type targetType, Type queryUseCaseType, ActionKind kind,
            Type useCaseType, bool isBulk, bool isRepeated, Type declaringType)
        {
            TargetKind = targetKind;
            TargetType = targetType;
            QueryUseCaseType = queryUseCaseType;
            Kind = kind;
            UseCaseType = useCaseType;
            IsBulk = isBulk;
            IsRepeated = isRepeated;
            DeclaringType = declaringType;
        }


        /// <summary>Gets what the action is declared for.</summary>
        public ActionTargetKind TargetKind { get; }

        /// <summary>Gets the entity type (<see cref="ActionTargetKind.Entity"/>) or the row type.</summary>
        public Type TargetType { get; }

        /// <summary>Gets the query use case of a list action; null for others.</summary>
        public Type QueryUseCaseType { get; }

        /// <summary>Gets what the action does.</summary>
        public ActionKind Kind { get; }

        /// <summary>Gets the use case interface the action opens or invokes.</summary>
        public Type UseCaseType { get; }

        /// <summary>Gets whether the action runs for the selected rows of a list: once (a dedicated use case), or once
        /// per row (<see cref="IsRepeated"/>).</summary>
        public bool IsBulk { get; }

        /// <summary>Gets whether the action runs once per selected row (<see cref="ListActionBuilder{TRow}.Repeat{TUseCase}"/>).</summary>
        public bool IsRepeated { get; }

        /// <summary>Gets the action a repeated action runs for each row: the row's entity's or its own Execute action;
        /// null for others.</summary>
        public ActionDeclaration RepeatedAction { get; internal set; }

        /// <summary>Gets the declaration class.</summary>
        public Type DeclaringType { get; }

        /// <summary>Gets the identifier of the plugin that declared the action; null for the app's.</summary>
        public string PluginId { get; internal set; }

        /// <summary>Gets whether the action starts or ends a session (enters or leaves a tenant, logs out): the GUI then
        /// starts a new scope (<see cref="ActionOutcome.SessionChanged"/>).</summary>
        public bool EndsSession { get; internal set; }

        /// <summary>Gets how a Navigate or Dialog action opens its form.</summary>
        public NavigationMode Mode { get; internal set; }

        /// <summary>Gets whether the GUI asks the use case's confirmation question first (for a repeated action, the
        /// bulk confirmation question, as the repeated action declares).</summary>
        public bool RequiresConfirmation
        {
            get => IsRepeated ? RepeatedAction?.RequiresConfirmation ?? false : _requiresConfirmation;
            internal set => _requiresConfirmation = value;
        }

        /// <summary>Gets whether the action deletes its entity.</summary>
        public bool RemovesEntity
        {
            get => IsRepeated ? RepeatedAction?.RemovesEntity ?? false : _removesEntity;
            internal set => _removesEntity = value;
        }

        /// <summary>Gets what happens to the target row (row actions), the selected rows (bulk) or the list (list
        /// actions without rows) once the action has run.</summary>
        public RowOutcome RowOutcome
        {
            get => IsRepeated ? RepeatedAction?.RowOutcome ?? RowOutcome.None : _rowOutcome;
            internal set => _rowOutcome = value;
        }


        /// <summary>The argument type the declaration gives the use case; null for none.</summary>
        internal Type ArgumentType { get; set; }

        /// <summary>Makes the use case argument from the source: the identity, the row or the selection.</summary>
        internal Func<object, object> Argument { get; set; }

        /// <summary>Gets a row navigation's reference from the row; null for none (an entity action's reference is
        /// the entity's identity).</summary>
        internal Func<object, IDomainEntityReference> Reference { get; set; }

        /// <summary>Gets a navigation's additional argument from the row; null for none.</summary>
        internal Func<object, object> NavigationArgument { get; set; }

        /// <summary>Conditions by target type (an entity, a details view, a row type); every one matching the target
        /// must hold.</summary>
        internal List<(Type TargetType, Func<object, bool> Condition)> Conditions { get; }
            = new List<(Type, Func<object, bool>)>();

        /// <summary>Row replacements by row type, from the old row and the use case result.</summary>
        internal List<(Type RowType, Type ResultType, Func<object, object, object> Replace)> Replacements { get; }
            = new List<(Type, Type, Func<object, object, object>)>();

        /// <summary>Invokes the use case; set at startup for Execute and Download.</summary>
        internal UseCaseMethod Invoker { get; set; }


        internal bool IsAvailableFor(object target)
        {
            if (IsRepeated) return RepeatedAction?.IsAvailableFor(target) ?? false;
            foreach (var (type, condition) in Conditions)
                if (type.IsInstanceOfType(target) && !condition(target)) return false;
            return true;
        }

        internal Func<object, object, object> GetReplacement(object row)
        {
            foreach (var (type, _, replace) in Replacements)
                if (type.IsInstanceOfType(row)) return replace;
            return null;
        }


        /// <inheritdoc />
        public override string ToString() => $"{Kind}{(IsRepeated ? " (repeated)" : IsBulk ? " (bulk)" : string.Empty)} " +
            $"{UseCaseType.FullName} for {(TargetKind == ActionTargetKind.List ? QueryUseCaseType.FullName : TargetType.FullName)}";
    }
}
